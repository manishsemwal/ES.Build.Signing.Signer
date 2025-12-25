// <copyright file="AdminHelperCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace SignCertInstaller.AdminHelper;

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text.Json;
using ES.Build.Signing.SignCertInstaller.Library.Shared;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
/// <summary>
/// Command for the Admin Helper.
/// </summary>
internal static class AdminHelperCommand
{
    public static int Run(string[] args)
    {
        // Check admin privileges first before any other operations
        if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
        {
            throw new InvalidOperationException("Admin helper must be run elevated to install certificates.");
        }
        string? requestFile = ParseRequestFile(args);
        if (string.IsNullOrWhiteSpace(requestFile))
        {
            throw new ArgumentException("Request file path is required.");
        }

        AdminCertInstallRequest? request = JsonSerializer.Deserialize<AdminCertInstallRequest>(File.ReadAllText(requestFile));
        if (request is null)
        {
            throw new InvalidOperationException("Failed to deserialize the request file.");
        } 

        Func<X509Certificate2Collection, X509Certificate2, X509Certificate2Collection>? storeContainsCertificate =
            CertificateMatchingHelper.CreateMatchingFunction(request.Criteria);

        IX509Wrapper wrapper = new CertificateFactory().CreateX509Wrapper();

        Dictionary<string, X509Certificate2> toInstall = request.CertificatesBase64.ToDictionary(
            kvp => kvp.Key,
            kvp => LoadCertificateFromBase64(kvp.Value)
        );

        // Prevent misuse for leaf/private-key installs; helper is intended for root/intermediate only.
        if (toInstall.Values.Any(c => c.HasPrivateKey))
        {
            throw new InvalidOperationException("Admin helper must not be used to install leaf certificates or certificates with private keys.");
        }

        X509Certificate2Collection certsFailedToInstall = wrapper.InstallCertificatesRange(
            new X509Certificate2Collection(toInstall.Select(kvp => kvp.Value).ToArray()),
            request.Exportable,
            request.StoreName,
            request.StoreLocation,
            3,
            storeContainsCertificate: storeContainsCertificate,
            action: request.Action,
            whatIf: request.WhatIf
        );

        if (certsFailedToInstall.Count > 0)
        {
            throw new InvalidOperationException($"Failed to process {certsFailedToInstall.Count} certificates.");
        }

        return 0;
    }

    private static string? ParseRequestFile(string[] args)
    {
        // Expect: adminhelpercommand /RequestFile <path> or --RequestFile <path>
        for (int i = 0; i < args.Length - 1; i++)
        {
            string current = args[i];
            if (current.Equals("/RequestFile", StringComparison.OrdinalIgnoreCase) ||
                current.Equals("--RequestFile", StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        // Support single token form: /RequestFile=<path> or --RequestFile=<path>
        foreach (string arg in args)
        {
            if (arg.StartsWith("/RequestFile=", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--RequestFile=", StringComparison.OrdinalIgnoreCase))
            {
                return arg[(arg.IndexOf('=') + 1)..];
            }
        }

        return null;
    }

    /// <summary>
    /// Load a certificate from base64 encoded data.
    /// Handles both PFX (with private key) and CER (public only) formats.
    /// </summary>
    /// <param name="base64Data">Base64 encoded certificate data</param>
    /// <returns>The loaded X509Certificate2</returns>
    private static X509Certificate2 LoadCertificateFromBase64(string base64Data)
    {
        byte[] certBytes = Convert.FromBase64String(base64Data);

        X509Certificate2 cert;
        try
        {
            // Prefer public-only CER load
            cert = X509CertificateLoader.LoadCertificate(certBytes);
        }
        catch (CryptographicException)
        {
            // Fallback to PFX load
            cert = X509CertificateLoader.LoadPkcs12(certBytes, string.Empty, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
        }

        if (cert.HasPrivateKey)
        {
            throw new InvalidOperationException("Admin helper must not install certificates with private keys (leaf certs).");
        }

        return cert;
    }
}
