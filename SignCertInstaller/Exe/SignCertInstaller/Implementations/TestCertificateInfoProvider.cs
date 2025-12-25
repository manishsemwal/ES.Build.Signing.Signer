// <copyright file="TestCertificateInfoProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Globalization;
using ES.Build.Signing.Utilities;

/// <summary>
/// Updates CertificateInfo files with details from key vault
/// </summary>
internal sealed class TestCertificateInfoProvider : ITestCertificateInfoProvider
{
    private AppSettings AppSettings { get; }

    private ICertificateFactory CertificateFactory { get; }
    private ITelemetryContext TelemetryContext { get; }
    private ISCILogger? Log { get; }

    private LongDirectoryInfo CertInfoFolder { get; set; }
    private LongDirectoryInfo UpdatedCertInfoFolder { get; set; }
    private LongDirectoryInfo FailedCertInfoFolder { get; set; }
    private LongDirectoryInfo UpdatedCertInfoFolderOld { get; set; }
    private LongDirectoryInfo FailedCertInfoFolderOld { get; set; }

    // Max number of tries to update a cert info xml
    private const int MaxTries = 3;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestCertificateInfoProvider"/> class.
    /// </summary>
    /// <param name="appSettings">The global settings.</param>
    /// <param name="certFactory">The factory for creating certificate objects</param>
    /// <param name="logger">The file logger</param>
    /// <param name="telemetryContext">The telemetry logger</param>
    public TestCertificateInfoProvider(
        AppSettings? appSettings = null,
        ICertificateFactory? certFactory = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;
        CertificateFactory = certFactory ?? new CertificateFactory();
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        Log = logger;

        CertInfoFolder = new LongDirectoryInfo(Environment.ExpandEnvironmentVariables(AppSettings.CertificateInfosLocation));
        UpdatedCertInfoFolder = new LongDirectoryInfo(Environment.ExpandEnvironmentVariables(AppSettings.UpdatedCertificateInfosLocation));
        UpdatedCertInfoFolderOld = new LongDirectoryInfo(Environment.ExpandEnvironmentVariables(AppSettings.UpdatedCertificateInfosLocationOld));
        FailedCertInfoFolder = new LongDirectoryInfo(Environment.ExpandEnvironmentVariables(AppSettings.FailedCertificateInfosLocation));
        FailedCertInfoFolderOld = new LongDirectoryInfo(Environment.ExpandEnvironmentVariables(AppSettings.FailedCertificateInfosLocationOld));

        if (!UpdatedCertInfoFolder.Exists)
        {
            UpdatedCertInfoFolder.Create();
        }

        if (!FailedCertInfoFolder.Exists)
        {
            FailedCertInfoFolder.Create();
        }

        if (!UpdatedCertInfoFolderOld.Exists)
        {
            UpdatedCertInfoFolderOld.Create();
        }

        if (!FailedCertInfoFolderOld.Exists)
        {
            FailedCertInfoFolderOld.Create();
        }
    }

    /// <inheritdoc/>
    public void UpdateCertificateInfos(CertData[] certInfos)
    {
        ArgumentNullException.ThrowIfNull(certInfos, nameof(certInfos));

        using var w = TelemetryContext.WatchMethod();

        IX509Wrapper wrapper = CertificateFactory.CreateX509Wrapper(TelemetryContext);
        Dictionary<string, string> certificateNameThumbprints = certInfos
            .ToDictionary(b => b.Name ?? "Unknown", b => b.Thumbprint ?? "Unknown");

        UpdateCertificateInfos(certificateNameThumbprints);
    }

    /// <inheritdoc/>
    public void UpdateCertificateInfos(Dictionary<string, string>? certificateNameThumbprints)
    {
        using var w = TelemetryContext.WatchMethod();

        // no certs to update
        if (certificateNameThumbprints is null || certificateNameThumbprints.Count == 0)
        {
            return;
        }

        int updated = 0;
        foreach (var kvp in certificateNameThumbprints)
        {
            if (UpdateCertificateInfo(kvp.Key, kvp.Value))
            {
                updated++;
            }
        }

        TelemetryContext.Info("Count of certificate infos", metrics: [
            new ("CertificateInfos Updated", updated),
            new ("CertificateInfos Considered", certificateNameThumbprints.Count)
        ]);
    }

    /// <inheritdoc/>
    public bool UpdateCertificateInfo(string certName, string certThumbprint)
    {
        using var w = TelemetryContext.WatchMethod();

        string certInfoFilePath = Path.ChangeExtension(
            Path.Combine(CertInfoFolder.FullName, certName),
            "xml");

        string altCertInfoFilePath = Path.ChangeExtension(
            Path.Combine(UpdatedCertInfoFolder.FullName, certName),
            "xml");

        // pick the path based on arguments
        string updatedCertInfoFilePath = AppSettings.UpdateTestCertificatesInPlace ?
            certInfoFilePath :
            altCertInfoFilePath;

        // Content for telemetry output
        KVP[] kvpFields =
        [
            new KVP("CertName", certName),
            new KVP("CertThumbprint", certThumbprint),
            new KVP("CertInfoFilepath", certInfoFilePath),
            new KVP("UpdatedCertInfoFilePath", updatedCertInfoFilePath),
            new KVP(nameof(AppSettings.UpdateTestCertificatesInPlace), AppSettings.UpdateTestCertificatesInPlace.ToString(CultureInfo.InvariantCulture))
        ];

        if (!RetryFileHelper.FileExists(certInfoFilePath))
        {
            TelemetryContext.Verbose("Not updating certificate info XML", kvpFields.Append(new KVP("Reason", "File not found")));
            return false;
        }

        bool resultNew = UpdateCertificateInfoRetry(certName, certInfoFilePath, updatedCertInfoFilePath, kvpFields, certThumbprint);

        // Write the certificates in the location old signer expects. This is only to support the fallback mechanism we have currently from Tarvalon to Legacy signer.
        // The below logic should be removed when legacy signer becomes obselete
        bool resultOld = true;

        if (!AppSettings.UpdateTestCertificatesInPlace)
        {
            string updatedCertInfoFilePathOld = Path.ChangeExtension(
               Path.Combine(UpdatedCertInfoFolderOld.FullName, certName),
               "xml");

            // Content for telemetry output
            KVP[] kvpFieldsOld =
            [
            new KVP("CertName", certName),
            new KVP("CertThumbprint", certThumbprint),
            new KVP("CertInfoFilepath", certInfoFilePath),
            new KVP("UpdatedCertInfoFilePath", updatedCertInfoFilePathOld),
            new KVP(nameof(AppSettings.UpdateTestCertificatesInPlace), AppSettings.UpdateTestCertificatesInPlace.ToString(CultureInfo.InvariantCulture))
            ];

            resultOld = UpdateCertificateInfoRetry(certName, certInfoFilePath, updatedCertInfoFilePathOld, kvpFieldsOld, certThumbprint, true);
        }

        return resultNew && resultOld;
    }

    private bool UpdateCertificateInfoRetry(string certName, string certInfoFilePath, string updatedCertInfoFilePath, KVP[] kvpFields, string certThumbprint, bool isOldUpdatedCertPath = false)
    {
        // Simple retry loop in case case of transient file IO issues
        int tries = 0;
        while (tries < MaxTries)
        {
            try
            {
                // Update the file and exit
                return UpdateCertificateInfoInternal(certInfoFilePath, updatedCertInfoFilePath, certThumbprint, kvpFields);
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception ex)
            {
                Thread.Sleep(2000);
                if (++tries >= MaxTries)
                {
                    // We've given it our best. Try to copy the failed file for review then throw the exception.
                    HandleXmlWriteFailure(certName, certInfoFilePath, updatedCertInfoFilePath, ex, kvpFields, isOldUpdatedCertPath);
                }
            }
#pragma warning restore CA1031 // Do not catch general exception types
        }
        return false;
    }

    // Attempt to update the cert info file without any try / catch / retry logic
    internal bool UpdateCertificateInfoInternal(string certInfoFilePath, string updatedCertInfoFilePath, string certThumbprint, KVP[] kvpFields)
    {
        ValidateXMLIsReadable(certInfoFilePath);
        string content = RetryFileHelper.ReadAllText(certInfoFilePath, TelemetryContext.Warning);
        string existingThumb = string.Empty;

        // Match the regular expression pattern against cert file contents.
        Match thumbprintMatch = RegexGenerators.ThumbprintMatcher().Match(content);

        // if these match, we are trying to do an update in place, and shouldn't delete the file!
        if (certInfoFilePath != updatedCertInfoFilePath)
        {
            // make sure we clear out any stale certificates
            if (IsCertificateAltInfoStale(updatedCertInfoFilePath, certThumbprint, kvpFields))
            {
                DeleteCertificateAltInfo(updatedCertInfoFilePath);
            }
        }
        if (!thumbprintMatch.Success)
        {
            TelemetryContext.Verbose("Not updating certificate info XML", kvpFields.Append(new KVP("Reason", "No thumbprint field")));
            return false;
        }
        else
        {
            existingThumb = thumbprintMatch.Groups[1].Value;
        }

        if (existingThumb.EqualsIgnoreCase(certThumbprint))
        {
            TelemetryContext.Verbose("Not updating certificate info XML", kvpFields.Append(new KVP("Reason", "File matches cert thumbprint")));
            return false;
        }

        TelemetryContext.Info("Updating certificate info XML", kvpFields
            .Append(new KVP("OldThumbprint", existingThumb))
            .Append(new KVP("NewXML", certThumbprint)));

        string certInfoDirectory = Path.GetDirectoryName(updatedCertInfoFilePath) ?? string.Empty;
        if (!Directory.Exists(certInfoDirectory))
        {
            TelemetryContext.Verbose("Creating alt path directory", kvpFields
                .Append(new KVP("AltCertificateInfoDirectory", certInfoDirectory)));

            Directory.CreateDirectory(certInfoDirectory);
        }

        FileInfo updatedCertInfoFileInfo = new(updatedCertInfoFilePath);
        if (updatedCertInfoFileInfo.Exists && updatedCertInfoFileInfo.IsReadOnly)
        {
            TelemetryContext.Verbose("Alt CertificateInfo file is marked Read-Only, removing attribute", kvpFields);

            RemoveFileAttr(updatedCertInfoFilePath, FileAttributes.ReadOnly);
        }

        //Save the file with updated thumbprint.
        string replacedContent = RegexGenerators.ThumbprintMatcher().Replace(content, $"<Thumbprint>{certThumbprint}</Thumbprint>");

        RetryFileHelper.WriteAllText(updatedCertInfoFilePath, replacedContent, TelemetryContext.Warning);

        ValidateXMLIsReadable(updatedCertInfoFilePath);
        return true;
    }

    private void RemoveFileAttr(string path, FileAttributes attrToRemove)
    {
        FileAttributes attributes = RetryFileHelper.GetFileAttributes(path, TelemetryContext.Warning);
        if ((attributes & attrToRemove) == attrToRemove)
        {
            RetryFileHelper.SetFileAttributes(path, attributes & ~attrToRemove, TelemetryContext.Warning);
        }
    }

    // Handler for XML write failures in UpdateCertificateInfo
    private void HandleXmlWriteFailure(string certName, string certInfoFilePath, string updatedCertInfoFilePath, Exception ex, KVP[] fields, bool isOldUpdatedCertPath = false)
    {
        Log?.Error(
            FormattableString.Invariant(
                $"Unable to update CertificateInfo for '{certName}' at '{updatedCertInfoFilePath}'"));

        TelemetryContext.Failed("Update certificate info", ex, fields);

        // make a safe best attempt to copy the failed file out to a location for review later
        string failedInfoFilePath = Path.ChangeExtension(
            Path.Combine(!isOldUpdatedCertPath ? FailedCertInfoFolder.FullName : FailedCertInfoFolderOld.FullName, $"{Environment.MachineName}-{TelemetryContext.Workflow.WorkflowId}-{certName}"),
            "xml");

        try
        {
            RetryFileHelper.CopyFile(certInfoFilePath, failedInfoFilePath, true, TelemetryContext.Warning);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception ex2)
        {
            TelemetryContext.Warning("Failed to copy xml file", ex2, fields
                .Append(new KVP("destination", failedInfoFilePath)));
        }
#pragma warning restore CA1031 // Do not catch general exception types

        throw ex;
    }

    internal bool IsCertificateAltInfoStale(string updatedCertInfoFilePath, string certThumbprint, KVP[] kvpFields)
    {
        if (!RetryFileHelper.FileExists(updatedCertInfoFilePath))
        {
            // no file means it isn't stale
            return false;
        }

        try
        {
            XDocument certInfoDoc = RetryFileHelper.LoadXDocument(updatedCertInfoFilePath, TelemetryContext.Warning);
            XNamespace ns = certInfoDoc.Root?.GetDefaultNamespace() ?? XNamespace.None;
            XElement? ThumbprintNode = certInfoDoc.Root?.Element(ns + "TestCertificateDetails")?.Element(ns + "Thumbprint");

            if (ThumbprintNode?.Value == certThumbprint)
            {
                // matching thumbprints is not stale
                return false;
            }
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            TelemetryContext.Warning("Unable to load alt cert to check for staleness", e, kvpFields);
        }
#pragma warning restore CA1031 // Do not catch general exception types

        // no matching thumbprint but the file exists, the file must be stale
        TelemetryContext.Info("Alt cert info stale", kvpFields);

        return true;
    }

    /// <summary>
    /// Validate the xml is readable, if we get an error, upload to blob storage and log to telemetry for debugging
    /// </summary>
    /// <param name="xmlFilePath">The xml file path</param>
    internal void ValidateXMLIsReadable(string xmlFilePath)
    {
        try
        {
            _ = RetryFileHelper.LoadXDocument(xmlFilePath, TelemetryContext.Verbose).Elements();
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            List<KVP> kvpFields =
            [
                new KVP(nameof(xmlFilePath), $"{xmlFilePath}"),
            ];

            LongFileInfo fileInfo = new(xmlFilePath);
            if (RetryFileHelper.FileExists(fileInfo.FullName))
            {
                // Limit the size of the content so it will fit in our telemetry event.
                // Typically the last part of the file is more interesting than the beginning.
                // Take last 3500 characters of file
                string xmlContents = RetryFileHelper.ReadAllText(xmlFilePath, TelemetryContext.Warning);
                if (xmlContents.Length > 3500)
                {
                    xmlContents = xmlContents.Substring(xmlContents.Length - 3500, 3500);
                }

                if (AppSettings.SaveDebugTelemetry is true)
                {
                    kvpFields.Add(new KVP($"{nameof(fileInfo.LastWriteTime)}", fileInfo.LastWriteTime.ToString(CultureInfo.InvariantCulture)));
                    kvpFields.Add(new KVP($"{nameof(fileInfo.Length)}", fileInfo.Length.ToString(CultureInfo.InvariantCulture)));
                    kvpFields.Add(new KVP($"{nameof(xmlContents)}", xmlContents));

                    // Make best effort to save to telemetry but do not block if it fails
                    this.TelemetryContext.Info("Saving xml file", context: kvpFields);
                }
                else
                {
                    this.TelemetryContext.Info("Not saving xml file", context: kvpFields);
                }
            }

            TelemetryContext.Failed($"XDocument.Load failed loading '{xmlFilePath}'", e, context: kvpFields);
            throw;
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }

    internal void DeleteCertificateAltInfo(string updatedCertInfoFilePath)
    {
        if (RetryFileHelper.FileExists(updatedCertInfoFilePath))
        {
            RetryFileHelper.DeleteFile(updatedCertInfoFilePath, TelemetryContext.Warning);
        }
    }
}