// <copyright file="AppSettings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: App Osg Wiki Auth

namespace ES.Build.Signing.SignCertInstaller.Types
{
    using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
    using System;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// A series of settings loaded from appsettings.json and overridden by the commandline
    /// </summary>
    public sealed class AppSettings
    {
        /// <summary>
        /// Default ClientID to use for Azure authentication.
        /// </summary>
        public const string DefaultClientID = "872cd9fa-d31f-45e0-9eab-6e460a02d1f1";

#pragma warning disable CA2211 // Non-constant fields should not be visible
        public static AppSettings Instance = new();
#pragma warning restore CA2211 // Non-constant fields should not be visible

        /// <summary>
        /// The application insights telemetry logging ID
        /// </summary>
        public string TelemetryConnectionString { get; set; } = "InstrumentationKey=823550df-458d-4e23-9612-6f863d1d489f;IngestionEndpoint=https://westus2-1.in.applicationinsights.azure.com/;LiveEndpoint=https://westus2.livediagnostics.monitor.azure.com/";

        /// <summary>
        /// The ClientID to use for Azure authentication
        /// </summary>
        public string ClientID { get; set; } = DefaultClientID;

        /// <summary>
        /// The osgwiki link to seek assistance at
        /// </summary>
        public string OsgWiki { get; set; } = "https://www.osgwiki.com/wiki/Signing_Error_Troubleshooting";

        /// <summary>
        /// <code>true</code> to use the Azure ARC identity of the local machine to access cert in the key vault. The local machine must have the Azure client installed and its identity must be granted access to the key vault.
        /// </summary>
        public bool UseAzureARC { get; set; }

        /// <summary>
        /// Tenant hosting the signing keyvaults.
        /// </summary>
        public string? TenantName { get; set; }

        /// <summary>
        /// The ID of the Azure tenant where the certificates are stored. Required for AzureARC scenarios only.
        /// </summary>
        public string? TenantID { get; set; }

        /// <summary>
        /// Determines whether or not to use the auth-cert for key-vault
        /// </summary>
        public bool UseAuthCert =>
            !string.IsNullOrEmpty(AuthCertSubjectName) &&
            AuthCertStoreName != null &&
            AuthCertStoreLocation != null;

        /// <summary>
        /// The subjectname of the auth cert
        /// </summary>
        public string? AuthCertSubjectName { get; set; }

        /// <summary>
        /// The storename of where the auth cert is located
        /// </summary>
        public string? AuthCertStoreName { get; set; }

        /// <summary>
        /// The storelocation of where the auth cert is located
        /// </summary>
        public StoreLocation? AuthCertStoreLocation { get; set; }

        /// <summary>
        /// Flag for saving debug telemetry (up to 4 kb per instance)
        /// </summary>
        public bool SaveDebugTelemetry { get; set; } = false;

        /// <summary>
        /// When set, it overrides the request config file auth settings with command line args.
        /// </summary>
        public bool OverrideRequestConfigAuthSettings { get; set; } = false;

        /// <summary>
        /// Boolean indicating the tool is being run in an official build environment
        /// </summary>
        public bool OfficialBuild
        {
            // Note - as the command line arguments derive directly from this class make OfficialBuild
            // forward to NonInteractive until we can update the callers
            // This scenario-dependent setting should probably go away and the active/non-interactive decision move to signer as the orchestration manager
            get
            {
                return NonInteractive;
            }
            set
            {
                NonInteractive = value;
            }
        }

        /// <summary>
        /// Boolean indicating the tool should run without user interaction.
        /// </summary>
        public bool NonInteractive { get; set; }

        /// <summary>
        /// Gets or sets the path to a legacy keyvault configuration json file
        /// Do not use this directly as it has been depreciated and only used for legacy arguments support
        /// </summary>
        [Obsolete("Please use Request instead as this is only here for legacy support")]
        public string[]? KeyVaultSetsConfiguration { get; set; }

        /// <summary>
        /// Gets or sets the path to a Request Configuration JSON file
        /// </summary>
        public string[]? Request { get; set; }

        /// <summary>
        /// Flag for whether or not certificates should be reinstalled if already present on the machine.
        /// </summary>
        /// <remarks>
        /// Useful when we correct a certificate storage bug or local validations
        /// </remarks>
        public bool ReinstallCerts
        {
            get => Action is CertAction.Reinstall;
            set
            {
                if (value is true)
                {
                    Action = CertAction.Reinstall;
                }
            }
        }

        /// <summary>
        /// Removes certificates from the machine instead of installing them. Does not remove roots or intermediates.
        /// </summary>
        /// <remarks>
        /// Recommended for cleanup phase in production signed builds after all required signing is done, or when rotating certs.
        /// </remarks>
        public bool Clean
        {
            get => Action is CertAction.Clean;
            set
            {
                if (value is true && Action is not CertAction.Reinstall)
                {
                    Action = CertAction.Clean;
                }
            }
        }

        /// <summary>
        /// Boolean to output verbose log messages for diagnostic purposes.
        /// </summary>
        public bool Verbose { get; set; }

        /// <summary>
        /// A path to a file or folder to write a log to.
        /// </summary>
        public string? LogPath { get; set; }

        /// <summary>
        /// The path to the certificate infos (may include environment variables)
        /// </summary>
        public string CertificateInfosLocation { get; set; } = "%RazzleToolPath%\\builddata\\certificates";

        /// <summary>
        /// The path to store the updated certificate infos (may include environment variables)
        /// </summary>
        public string UpdatedCertificateInfosLocation { get; set; } = "%OSBuildToolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\certificates";

        /// <summary>
        /// The path to store the updated certificate infos (may include environment variables)
        /// </summary>
        public string UpdatedCertificateInfosLocationOld { get; set; } = "%OBJECT_ROOT%\\%_BuildAlt%\\certificates";

        /// <summary>
        /// The path to store certificate info files that failed to be updated (may include environment variables)
        /// </summary>
        public string FailedCertificateInfosLocation { get; set; } = "%OSBuildToolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\certificates\\failed";

        /// <summary>
        /// The path to store certificate info files that failed to be updated (may include environment variables)
        /// </summary>
        public string FailedCertificateInfosLocationOld { get; set; } = "%OBJECT_ROOT%\\%_BuildAlt%\\certificates\\failed";

        /// <summary>
        /// If true (default), the <see cref="UpdatedCertificateInfosLocation"/> is ignored and the test certificate infos are updated in place
        /// </summary>
        public bool UpdateTestCertificatesInPlace { get; set; } = true;

        /// <summary>
        /// Specifies which action to take with the certificates. Options are Install | Reinstall | Clean | DeepClean
        /// </summary>
        public CertAction Action { get; set; } = CertAction.Install;

        /// <summary>
        /// Writes telemetry and console output but does not install or delete any certificates.
        /// </summary>
        public bool WhatIf { get; set; }

        /// <summary>
        /// Path to SignCertInstaller.exe used by BootstrapCerts.exe to install certificates.
        /// </summary>
        public string? SelfBinaryPath { get; set; }

        /// <summary>
        /// All Containment Flags
        /// </summary>
        public Dictionary<string, string> Flags { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// When true, automatically attempt to elevate to admin for root certificate installation.
        /// Should be set to true by callers like BootstrapCerts that support interactive elevation.
        /// </summary>
        public bool AutoElevate { get; set; } = false;
    }
}