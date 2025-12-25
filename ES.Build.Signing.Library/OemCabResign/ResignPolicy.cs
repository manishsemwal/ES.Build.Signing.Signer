// <copyright file="ResignPolicy.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Util

namespace ES.Build.Signing.Library.OemCabResign;

using System.Security.Cryptography;

/// <summary>
/// Performs staging and sign staged files.
/// </summary>
public sealed class ResignPolicy
{
    /// <summary>
    /// EKU value for Windows Phone Hal.
    /// </summary>
    private const string WpHalEku = "1.3.6.1.4.1.311.76.5.20";
    private const string IumEku = "1.3.6.1.4.1.311.10.3.37";

    private const string UapFirstPartyEku = "1.3.6.1.4.1.311.76.5.100";
    private const string UapSecondPartyEku = "1.3.6.1.4.1.311.76.5.200";
    private const string UapThirdPartyEku = "1.3.6.1.4.1.311.76.5.300";

    /// <summary>
    /// Gets the oem scenario to resign with.
    /// </summary>
    public string OemScenario { get; }

    private readonly Dictionary<string, List<string>> Batches;

    private bool IsFilesResigned = false;

    /// <summary>
    /// Gets the status i.e if file has be resigned or not.
    /// </summary>
    public bool FilesResigned => IsFilesResigned;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResignPolicy"/> class.
    /// </summary>
    /// <param name="oemScenario">Oem scenario name to signerWrapper under</param>
    public ResignPolicy(string oemScenario)
    {
        if (!oemScenario.EqualsIgnoreCase(OptionsConstants.OemScenario))
        {
            throw new ArgumentOutOfRangeException(nameof(oemScenario));
        }
        OemScenario = oemScenario;

        Batches = [];
    }

    /// <summary>
    /// Extract EKU object identifier.
    /// </summary>
    /// <param name="cert">The certificate to write</param>
    /// <returns>List of EKU object identifier</returns>
    private static List<string> ExtractEkuOiDs(X509Certificate2 cert)
    {
        // ReSharper disable once InconsistentNaming - OID is industry acronym
        List<string> ekuOIDs = [];
        try
        {
            foreach (X509Extension extension in cert.Extensions)
            {
                if (string.Equals(extension.Oid?.FriendlyName, "Enhanced Key Usage", StringComparison.InvariantCulture))
                {
                    if (extension is X509EnhancedKeyUsageExtension ekuExtension)
                    {
                        foreach (Oid item in ekuExtension.EnhancedKeyUsages)
                        {
                            if (item.Value is not null)
                            {
                                ekuOIDs.Add(item.Value);
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // ignored
        }

        return ekuOIDs;
    }

    /// <summary>
    /// Gets poilicy name for files.
    /// </summary>
    /// <param name="fileName">Path to file to be signed</param>
    /// <param name="hashUtilWrapper">HashUtil tool</param>
    /// <returns>Scenario for file signing</returns>
    private static string ResignPolicyNameForFile(string fileName, HashUtilWrapper hashUtilWrapper)
    {
        X509Certificate2? cert2 = null;

        try
        {
            // X509CertificateLoader does not support loading cert from signed file https://github.com/dotnet/runtime/discussions/108740
            // Suppress warning until we have a better way to do this.
#pragma warning disable SYSLIB0057
            X509Certificate cert = X509Certificate.CreateFromSignedFile(fileName);
            cert2 = new X509Certificate2(cert);
#pragma warning restore SYSLIB0057
        }
        // ReSharper disable once EmptyGeneralCatchClause
        catch
        {
        }

        if (cert2 is null)
        {
            return string.Empty;
        }

        List<string> ekuOids = ExtractEkuOiDs(cert2);

        if (ekuOids is not null)
        {
            bool isPageHashSignature = false;

            // Appx / appxbundles can only be signed by the certificate that matches their manifest so any
            // resigning must match the EKU for the UAP apps and the common name
            string appxScenario = string.Empty;
            if (ekuOids.Contains(UapFirstPartyEku))
            {
                appxScenario = "UapFirstParty";
            }
            if (ekuOids.Contains(UapSecondPartyEku))
            {
                appxScenario = "UapSecondParty";
            }
            if (ekuOids.Contains(UapThirdPartyEku))
            {
                appxScenario = "UapThirdParty";
            }

            if (!string.IsNullOrEmpty(appxScenario))
            {
                Log.Info($"Cert subject name is:{cert2.SubjectName.Name}");
                if (string.IsNullOrEmpty(cert2.SubjectName.Name) ||
                    -1 == cert2.SubjectName.Name.IndexOf("CN = Microsoft Corporation, O = Microsoft Corporation, L = Redmond, S = Washington, C = US", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Info($"Skipping resigning of {fileName} as the appx has subject name '{cert2.SubjectName.Name}'");
                    return string.Empty;
                }
                return appxScenario;
            }

            bool isHalSignature = ekuOids.Any(oid => WpHalEku.EqualsIgnoreCase(oid));
            bool isIumSignature = ekuOids.Any(oid => IumEku.EqualsIgnoreCase(oid));

            //Since the file is signed, check if it is signed with / PH option
            if (hashUtilWrapper.FileHasPageHashes(fileName))
            {
                isPageHashSignature = true;
            }

            if (isHalSignature)
            {
                return isPageHashSignature ? "HalWPPageHash" : "HalWP";
            }
            if (isIumSignature)
            {
                return "IUMProtectedProcess";
            }

            return isPageHashSignature ? "WscvWpPageHash" : "WscvWpFileHash";
        }
        return string.Empty;
    }

    /// <summary>
    /// Stage files wrt scenarios.
    /// </summary>
    /// <param name="fileName">Path to file to be signed</param>
    /// <param name="hashUtilWrapper">HashUtil tool</param>
    public void StageResignFile(string fileName, HashUtilWrapper hashUtilWrapper)
    {
        string signingScenario = ResignPolicyNameForFile(fileName, hashUtilWrapper);
        if (string.IsNullOrEmpty(signingScenario))
        {
            return;
        }

        // If file is read-only, reset its attributes
        FileAttributes attributes = RetryFileHelper.GetFileAttributes(fileName, Log.InfoTelemetry);
        if ((attributes & System.IO.FileAttributes.ReadOnly) == System.IO.FileAttributes.ReadOnly)
        {
            RetryFileHelper.SetFileAttributes(fileName, attributes & ~System.IO.FileAttributes.ReadOnly, Log.InfoTelemetry);
        }

        if (!Batches.ContainsKey(signingScenario))
        {
            Batches[signingScenario] = [];
        }
        Batches[signingScenario].Add(fileName);
    }

    /// <summary>
    /// Resigns staged files.
    /// </summary>
    /// <param name="signer">Resigns a file with a tool</param>
    public void ResignStagedFiles(SignerWrapper signer)
    {
        foreach (string key in Batches.Keys)
        {
            signer.SignFiles(Batches[key], key);
            IsFilesResigned = true;
        }
    }
}