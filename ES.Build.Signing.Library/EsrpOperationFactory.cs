// <copyright file="EsrpOperationFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;
using System;
using System.Linq;
using System.Security.Cryptography;
using ES.Build.Signing.Data.DataModels;
using MS.Ess.EsrpClient.Contracts.Sign.V1;

/// <summary>
/// Provides factory methods for creating and configuring <see cref="Operation"/> instances based on specified
/// scenarios, operation data, and certificate information.
/// </summary>
/// <remarks>This class is designed to streamline the creation of various types of signing operations by
/// encapsulating the logic for configuring operations based on predefined templates, parameters, and scenarios. It
/// supports multiple signing methods, including Authenticode, NuGet, and PKCS7 signing.</remarks>
public static class EsrpOperationFactory
{
    private const string SignToolSign = "signtoolsign";
    private const string SignToolSignNoVerify = "signtoolsignnoverify";
    private const string SignToolDigestSign = "signtooldigestsign";
    private const string NuGetSign = "nugetsign"; // TODO: what's up with this one?
    private const string OpcSign = "opcsign";
    private const string StrongName = "strongnamesign"; // TODO: strongname support
    private const string SignToolPKCS7Sign = "signtoolpkcs7sign";
    private const string SignToolSha256 = "authenticode_signtool_fdsha256";

    /// <summary>
    /// Creates an array of operations based on the provided scenario handle and certificate information.
    /// </summary>
    /// <param name="scenarioHandle">The handle to the scenario containing the operation data. The <see cref="ScenarioHandle.PrsOperationData"/>
    /// property must not be null.</param>
    /// <param name="certInfo">The certificate information used to configure the operations.</param>
    /// <returns>An array of <see cref="Operation"/> objects created from the operation data in the scenario handle.</returns>
    /// <exception cref="ArgumentException">Thrown if <paramref name="scenarioHandle"/> does not have its <see cref="ScenarioHandle.PrsOperationData"/>
    /// property set.</exception>
    public static Operation[] CreateOperations(ScenarioHandle scenarioHandle, CertificateInfo certInfo) // TODO: we should not have a dependency on CerificateInfos :(
        => scenarioHandle.PrsOperationData?.Operations is not null
            ? [.. scenarioHandle.PrsOperationData.Operations.Select(opData => CreateOperation(scenarioHandle, opData, certInfo))]
            : throw new ArgumentException($"{nameof(scenarioHandle.PrsOperationData)} must be set.");

    /// <summary>
    /// Creates and configures an <see cref="Operation"/> instance based on the provided scenario, operation data, and
    /// certificate information.
    /// </summary>
    /// <remarks>The type and configuration of the returned <see cref="Operation"/> depend on the <paramref
    /// name="opData"/> provided: - If <paramref name="opData"/> specifies a template, a <see
    /// cref="DynamicSigningOperation"/> is created and configured with the template and subject name. - Otherwise, a
    /// <see cref="StaticSigningOperation"/> is created.  The operation's behavior is further customized based on the
    /// operation code in <paramref name="opData"/>. Specific operation codes may result in additional configuration or
    /// behavior adjustments.  Any additional parameters in <paramref name="opData.Parameters"/> are added to the
    /// operation, overwriting any default values.</remarks>
    /// <param name="scenarioHandle">The handle to the scenario that provides context for the operation. Cannot be <see langword="null"/>.</param>
    /// <param name="opData">The data describing the operation to be created, including templates, parameters, and operation codes. Cannot be
    /// <see langword="null"/>.</param>
    /// <param name="certInfo">The certificate information used to configure the operation. Cannot be <see langword="null"/>.</param>
    /// <returns>An <see cref="Operation"/> instance configured according to the provided parameters and operation type.</returns>
    public static Operation CreateOperation(ScenarioHandle scenarioHandle, EsrpOperationData opData, CertificateInfo certInfo)
    {
        ArgumentNullException.ThrowIfNull(scenarioHandle);
        ArgumentNullException.ThrowIfNull(scenarioHandle.Scenario);
        ArgumentNullException.ThrowIfNull(opData);
        ArgumentNullException.ThrowIfNull(certInfo);

        Operation op = opData.Template.IsNullOrEmpty()
            ? new StaticSigningOperation()
            : new DynamicSigningOperation()
            {
                CertTemplateName = opData.Template,
                CertSubjectName = opData.Subject
            };

        op.OperationCode = opData.OperationCode;
        op.KeyCode = opData.KeyCode;
        op.Parameters = new(StringComparer.OrdinalIgnoreCase);

        Scenario sc = scenarioHandle.Scenario;

        op = opData.OperationCode.ToLower() switch
        {
            SignToolDigestSign => BuildSignToolOperation(op, opData, sc, certInfo),
            SignToolSign => BuildSignToolOperation(op, opData, sc, certInfo),
            SignToolSignNoVerify => BuildSignToolOperation(op, opData, sc, certInfo, skipDigestChecks: true),
            SignToolSha256 => BuildSignToolOperation(op, opData, sc, certInfo, alg: false, hashType: false),
            OpcSign => BuildSignToolOperation(op, opData, sc, certInfo, hashType: false, opus: false),
            SignToolPKCS7Sign => BuildSignToolOperation(op, opData, sc, certInfo, p7: true, hashType: false, opus: false),
            _ => op
        };

        // This should add any remaining parameters from the, overwriting any defaults
        opData.Parameters?.ForEach(p => op.Parameters[p.Key] = p.Value);

        return op;
    }

    private static Operation BuildSignToolOperation(
        Operation op,
        EsrpOperationData opData,
        Scenario scenario,
        CertificateInfo? certInfo = null,
        bool alg = true,
        bool opus = true,
        bool hashType = true,
        bool p7 = false,
        bool skipDigestChecks = false)
    {
        op.Parameters ??= new(StringComparer.OrdinalIgnoreCase);

        if (p7)
        {
            AddP7(op, scenario?.P7Info);
        }

        if (opus)
        {
            AddOpusInfo(op, certInfo?.ReleaseCertificateDetails);
        }

        if (alg)
        {
            AddFileDigest(op, scenario.Algorithm);
        }

        if (hashType)
        {
            AddPageHashType(op, scenario.Hash);
        }

        if (opData.TimeStamp)
        {
            AddTimestamp(op);
        }

        if (skipDigestChecks)
        {
            AddSkipDigestChecks(op);
        }

        return op;
    }

    private static Operation AddFileDigest(Operation op, AlgorithmType? alg)
    {
        // Technically we should be able to use the default hash algorithm for the certificate by
        // using "certHash" for signtool, but ESRP doesn't support that yet.
        if (!alg.HasValue)
        {
            throw new ArgumentNullException(nameof(alg));
        }

#pragma warning disable CS0618 // Type or member is obsolete
        string algorithm = alg switch
        {
            AlgorithmType.Sha2 => HashAlgorithmName.SHA256.Name,
            AlgorithmType.Sha384 => HashAlgorithmName.SHA384.Name,
            _ => throw new ArgumentException($"{nameof(AlgorithmType)} '{Enum.GetName(alg.Value)}' is not supported")
        };
#pragma warning restore CS0618 // Type or member is obsolete

        op.Parameters.Add("FileDigest", $"/fd \"{algorithm}\"");
        return op;
    }

    private static Operation AddOpusInfo(Operation op, ReleaseCertificateDetails certDetails)
    {
        ArgumentNullException.ThrowIfNull(certDetails);
        op.Parameters.Add("OpusName", certDetails.DisplayName);
        op.Parameters.Add("OpusInfo", certDetails.Url.ToString());

        return op;
    }

    private static Operation AddP7(Operation op, P7Info p7Info)
    {
        ArgumentNullException.ThrowIfNull(p7Info);

        string p7EkuValue = p7Info.P7Eku.IsNullOrEmpty()
            ? throw new ArgumentException("P7 signing requires a P7EKU argument.")
            : p7Info.P7Eku;

        string p7CeValue = Enum.GetName(p7Info.P7ce)
            ?? throw new ArgumentException($"{nameof(P7Info.P7ce)} '{p7Info.P7ce}' is not supported");

        op.Parameters.Add("P7CE", $"/p7ce {p7CeValue}");
        op.Parameters.Add("P7EKU", p7EkuValue);

        return op;
    }

    private static Operation AddPageHashType(Operation op, HashType? hashType)
    {
        if (!hashType.HasValue)
        {
            throw new ArgumentNullException(nameof(hashType));
        }

        string hashTypeArg = hashType switch
        {
            HashType.Page => "/PH",
            HashType.File => "/NPH",
            HashType.Block => "/NPH",
            _ => throw new ArgumentException($"{nameof(HashType)} '{Enum.GetName(hashType.Value)}' is not supported")
        };

        op.Parameters["PageHash"] = hashTypeArg;

        return op;
    }

    private static void AddSkipDigestChecks(Operation op)
    {
        op.Parameters.Add("SkipDigestSignSourceFileHash", "true");
        op.Parameters.Add("SkipDigestSignDestinationFileHash", "true");
        op.Parameters.Add("SkipDigestSignTempFileCopy", "true");
    }

    private static Operation AddTimestamp(Operation op)
    {
        op.Parameters.Add("TimeStamp", "/tr \"http://rfc3161.gtm.corp.microsoft.com/TSS/HttpTspServer\" /td sha256");
        return op;
    }
}
