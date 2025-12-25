// <copyright file="FileWriter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.Utilities;

/// <summary>
/// A helper class for specific file write scenarios
/// </summary>
internal sealed class FileWriter : IFileWriter
{
    /// <summary>
    /// Singleton self-building instance.
    /// </summary>
    public static FileWriter Instance = new();

    /// <summary>
    /// Lock to ensure single access to the file.
    /// </summary>
    private static readonly object FileLock = new();

    /// <summary>
    /// Gets the telemetry context.
    /// </summary>
    private ITelemetryContext TelemetryContext { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileWriter"/> class.
    /// </summary>
    /// <param name="telemetryContext">The telemetry context</param>
    public FileWriter(ITelemetryContext? telemetryContext = null)
    {
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
    }

    /// <summary>
    /// Writes a byte array of a secret value to a file while holding a lock to prevent multi-writes.
    /// </summary>
    /// <param name="secret">The KeyVaultSecret to write</param>
    /// <param name="filePath">The file to write to</param>
    /// <exception cref="ArgumentNullException"></exception>
    public void WriteSecretValueToFile(KeyVaultSecret secret, string filePath)
    {
        ArgumentNullException.ThrowIfNull(secret, nameof(secret));
        ArgumentNullException.ThrowIfNull(secret.Name, $"{nameof(secret)}.{nameof(secret.Name)}");
        ArgumentNullException.ThrowIfNull(filePath);

        string resolvedFilePath = Environment.ExpandEnvironmentVariables(filePath);
        CreateDirectoryAndMakeFileWriteable(resolvedFilePath);

        byte[] bytes = Convert.FromBase64String(secret.Value);

        lock (FileLock)
        {
            using FileStream fs = RetryFileHelper.CreateFile(resolvedFilePath, TelemetryContext.Warning);
            fs.Write(bytes);
        };

        TelemetryContext.Verbose("Secret Value Written To File", [
            new KVP("ResolvedFilePath", resolvedFilePath)
        ]);
    }

    /// <summary>
    /// Writes a byte array of a secret to a file while holding a lock to prevent multi-writes.
    /// </summary>
    /// <param name="secret">The KeyVaultSecret to write</param>
    /// <param name="fileWriteSecretSpecification">The specification</param>
    public void WriteSecretToFile(KeyVaultSecret? secret, FileWriteSecretSpecification? fileWriteSecretSpecification)
    {
        ArgumentNullException.ThrowIfNull(secret, nameof(secret));
        ArgumentNullException.ThrowIfNull(secret.Name, $"{nameof(secret)}.{nameof(secret.Name)}");
        ArgumentNullException.ThrowIfNull(fileWriteSecretSpecification);

        string destinationFilePath = fileWriteSecretSpecification.FullPath;
        using ITelemetryWatcher w = TelemetryContext.WatchMethod(
        [
            new KVP($"{nameof(secret)}.{nameof(secret.Properties)}", JsonConvert.SerializeObject(secret.Properties)),
            new KVP(nameof(destinationFilePath), destinationFilePath)
        ]);

        if (secret?.Properties?.Enabled is false)
        {
            TelemetryContext.Info("Skip secret because it is disabled",
            [
                new KVP(nameof(secret.Name), secret?.Name)
            ]);
            return;
        }

        const string pfxExtension = ".pfx";
        const string cerExtension = ".cer";

        string fileExtension = Path.GetExtension(destinationFilePath);
        if (string.IsNullOrEmpty(fileExtension) ||
            (!fileExtension.Equals(pfxExtension, StringComparison.OrdinalIgnoreCase) &&
            !fileExtension.Equals(cerExtension, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"{nameof(WriteSecretToFile)}: Invalid file path, expected {pfxExtension} or {cerExtension} file extension for {nameof(destinationFilePath)}: {destinationFilePath}");
        }

        string resolvedFilePath = Environment.ExpandEnvironmentVariables(destinationFilePath);
        CreateDirectoryAndMakeFileWriteable(resolvedFilePath);

        // Convert the secret to a X509Certificate2 object
        byte[] pfxBytes = Convert.FromBase64String(secret.Value);

        X509ContentType certContentType = X509Certificate2.GetCertContentType(pfxBytes);
        using X509Certificate2 certificate = certContentType switch
        {
            X509ContentType.Pkcs12 => X509CertificateLoader.LoadPkcs12(
                pfxBytes,
                string.Empty,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet,
                new Pkcs12LoaderLimits()
                {
                    // Preserves the certificate alias, also known as the friendly name.
                    PreserveCertificateAlias = true
                }),
            X509ContentType.Cert => X509CertificateLoader.LoadCertificate(pfxBytes),
            _ => throw new InvalidOperationException($"Unsupported certificate content type: {certContentType} for {secret.Name}")
        };

        const string undefined = "undefined";

        CertData certInfo = new()
        {
            Algorithm = certificate.SignatureAlgorithm?.FriendlyName ?? undefined,
            Issuer = certificate.Issuer ?? undefined,
            Name = secret.Name ?? undefined,
            SerialNumber = certificate.SerialNumber ?? undefined,
            Subject = certificate.Subject ?? undefined,
            Tags = new Dictionary<string, string>(secret?.Properties?.Tags ?? new Dictionary<string, string>()),
            Thumbprint = certificate.Thumbprint ?? undefined,
            UpdatedOn = secret?.Properties?.UpdatedOn,
            ValidFrom = certificate.NotBefore,
            ValidTo = certificate.NotAfter,
            VaultUri = secret?.Properties?.VaultUri ?? new Uri(undefined),
        };

        string json = certInfo.Serialize();
        string workingDirectory = Path.GetDirectoryName(resolvedFilePath);
        string certDataDestinationFilePath = Path.Combine(workingDirectory, secret.Name);
        RetryFileHelper.WriteAllText($"{certDataDestinationFilePath}.certinfo", json);

        byte[]? certificateData = null;

        if (fileExtension.Equals(pfxExtension, StringComparison.OrdinalIgnoreCase))
        {
            // Create password with seed derived from certinfo data.
            // The password is obfuscated and can be discovered with the certinfo contents.
            string password = InstallScenarioPassword.GetPassword(fileWriteSecretSpecification.Password);

            // Export the certificate to a PFX file and lock with a password
            certificateData = certificate.Export(X509ContentType.Pfx, password);
        }
        else if (fileExtension.Equals(cerExtension, StringComparison.OrdinalIgnoreCase))
        {
            // .cer files do not support passwords.
            certificateData = certificate.Export(X509ContentType.Cert);
        }

        // Write the PFX data to a file
        if (certificateData != null)
        {
            lock (FileLock)
            {
                RetryFileHelper.WriteAllBytes(resolvedFilePath, certificateData);
            }

            TelemetryContext.Verbose("Certificate Written To File", [
                new KVP("ResolvedFilePath", resolvedFilePath)
            ]);
        }
        else
        {
            throw new InvalidOperationException($"Unable to export certificate '{secret.Name}'... {nameof(certificateData)} is null. This might be due to an unsupported file extension.");
        }
    }

    /// <summary>
    /// Create directory and make file writable if set with ReadOnly file attribute
    /// </summary>
    /// <param name="filePath">The file to write to</param>
    private void CreateDirectoryAndMakeFileWriteable(string filePath)
    {
        RetryFileHelper.CreateDirectory(LongPath.GetDirectoryName(filePath), TelemetryContext.Warning);
        if (RetryFileHelper.FileExists(filePath))
        {
            FileAttributes attributes = RetryFileHelper.GetFileAttributes(filePath, TelemetryContext.Warning);
            FileAttributes attrToRemove = FileAttributes.ReadOnly;
            if ((attributes & attrToRemove) == attrToRemove)
            {
                RetryFileHelper.SetFileAttributes(filePath, attributes & ~attrToRemove, TelemetryContext.Warning);
            }
        }
    }
}