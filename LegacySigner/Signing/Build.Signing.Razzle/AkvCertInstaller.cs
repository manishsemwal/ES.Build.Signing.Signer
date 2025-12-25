// ----------------------------------------------------------------------------------------
// <copyright file="AkvCertInstaller.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Microsoft.Internal.Windows.Tools.Build.Utilities.Logging;

    /// <summary>
    /// Wrapper on tooling to install certs from Azure Key Vault
    /// </summary>
    public sealed class AkvCertInstaller : PathProviderBase, IAkvCertInstaller
    {
        private IBuildConfigProvider BuildConfigProvider { get; }
        private IProcessExecutor ProcessExecutor { get; }

        public AkvCertInstaller(
            IBuildConfigProvider buildConfigProvider,
            IProcessExecutor processExec)
        {
            BuildConfigProvider = buildConfigProvider;
            ProcessExecutor = processExec;
        }

        // Names of build config keys that we read
        public const string AkvCertInstallerNoninteractiveKey = "signing.policy.akvnoninteractive";
        public const string AkvCertInstallerAuthCertSubjectNameKey = "signing.policy.akvcertinstall.authcertsubjectname";
        public const string AkvCertInstallerAuthCertStoreNameKey = "signing.policy.akvcertinstall.authcertstorename";
        public const string AkvCertInstallerAuthCertStoreLocationNameKey = "signing.policy.akvcertinstall.authcertstorelocation";
        public const string AkvCertInstallerAuthClientIdKey = "signing.policy.akvcertinstall.clientid";
        public const string AkvCertInstallerUseAzureArcAuthKey = "signing.policy.akvcertinstall.useazurearc";
        public const string AkvCertInstallerAzureTenantIdKey = "signing.policy.akvcertinstall.azuretenantid";
        public const string AkvCertInstallerVerboseKey = "signing.policy.akvcertinstall.verbose";

        // Get the corresponding values from build config and assign to properties
        private const string SignCertInstallerSymbol = "SIGNCERTINSTALLER";
        public static string AkvToolPathProvider => GetCommandForSymbol(SignCertInstallerSymbol, "SignCertInstallerPath");
        public bool AkvCertInstallerNoninteractive => !string.IsNullOrEmpty(BuildConfigProvider.GetConfig(AkvCertInstallerNoninteractiveKey, string.Empty));
        public string AkvCertInstallerAuthCertSubjectName => BuildConfigProvider.GetConfig(AkvCertInstallerAuthCertSubjectNameKey, string.Empty);
        public string AkvCertInstallerAuthCertStore => BuildConfigProvider.GetConfig(AkvCertInstallerAuthCertStoreNameKey, "My");
        public string AkvCertInstallerAuthCertStoreLocation => BuildConfigProvider.GetConfig(AkvCertInstallerAuthCertStoreLocationNameKey, "CurrentUser");
        public string AkvCertInstallerAuthClientId => BuildConfigProvider.GetConfig(AkvCertInstallerAuthClientIdKey, string.Empty);
        public bool AkvCertInstallerUseAzureArcAuth => !string.IsNullOrEmpty(BuildConfigProvider.GetConfig(AkvCertInstallerUseAzureArcAuthKey, string.Empty));
        public string AkvCertInstallerAzureTenantId => BuildConfigProvider.GetConfig(AkvCertInstallerAzureTenantIdKey, string.Empty);
        public bool AkvCertInstallerVerboseMode => !string.IsNullOrEmpty(BuildConfigProvider.GetConfig(AkvCertInstallerVerboseKey, string.Empty));

        /// <summary>
        /// Uses tooling to get certificates from azure key vault
        /// </summary>
        /// <returns>True if certificates were installed</returns>
        [SuppressMessage("Microsoft.Naming", "CA2204")]
        public SignerReturnCode Install(string vaultConfigFile)
        {
            bool nonInteractive = AkvCertInstallerNoninteractive;

            var commandArguments = Environment.ExpandEnvironmentVariables(
                FormattableString.Invariant($"/KeyVaultSetsConfiguration={vaultConfigFile} /OfficialBuild={nonInteractive}")
            );

            var akvCertInstallerAuthCertSubjectName = AkvCertInstallerAuthCertSubjectName;

            if (AkvCertInstallerUseAzureArcAuth)
            {
                // Authenticate with the Azure ARC credentials on the machine
                var akvCertInstallerAzureTenantId = AkvCertInstallerAzureTenantId;
                if (string.IsNullOrEmpty(akvCertInstallerAzureTenantId))
                {
                    Logger.LogError(FormattableString.Invariant($"Build config contains value for {AkvCertInstallerUseAzureArcAuthKey} but not {AkvCertInstallerAzureTenantIdKey}"));
                    return SignerReturnCode.Failure;
                }

                commandArguments = FormattableString.Invariant($"{commandArguments} /UseAzureARC /TenantID={akvCertInstallerAzureTenantId}");
            }
            else if (!string.IsNullOrEmpty(akvCertInstallerAuthCertSubjectName))
            {
                // Authenticate with a request signing certificate
                var akvCertInstallerClientId = AkvCertInstallerAuthClientId;
                if(string.IsNullOrEmpty(akvCertInstallerClientId))
                {
                    Logger.LogError(FormattableString.Invariant($"Build config contains value for {AkvCertInstallerAuthCertSubjectNameKey} but not {AkvCertInstallerAuthClientIdKey}"));
                    return SignerReturnCode.Failure;
                }

                commandArguments = FormattableString.Invariant($"{commandArguments} /AuthCertSubjectName={akvCertInstallerAuthCertSubjectName} /ClientId={akvCertInstallerClientId}");

                var akvCertInstallerAuthCertStore = AkvCertInstallerAuthCertStore;
                if (!string.IsNullOrEmpty(akvCertInstallerAuthCertSubjectName))
                {
                    commandArguments = FormattableString.Invariant($"{commandArguments} /AuthCertStoreName={akvCertInstallerAuthCertStore}");
                }

                var akvCertInstallerAuthCertStoreLocation = AkvCertInstallerAuthCertStoreLocation;
                if (!string.IsNullOrEmpty(akvCertInstallerAuthCertStoreLocation))
                {
                    commandArguments = FormattableString.Invariant($"{commandArguments} /AuthCertStoreLocation={akvCertInstallerAuthCertStoreLocation}");
                }
            }

            if (AkvCertInstallerVerboseMode)
            {
                commandArguments = FormattableString.Invariant($"{commandArguments} /Verbose");
            }

            Console.WriteLine($"Starting SignCertInstaller from {AkvToolPathProvider} with the following arguments: {commandArguments}");

            var result = ProcessExecutor.Execute(
                Tracer.TraceInformation,
                AkvToolPathProvider,
                commandArguments
            );

            Trace.TraceInformation(FormattableString.Invariant($"SignCertInstaller returned '{result.ReturnCode.Value}' for '{result.Command} {result.Arguments}'"));
            result.ProcessOutput.LogOutput(Tracer.TraceInformation, Tracer.TraceInformation);

            Console.WriteLine(FormattableString.Invariant($"SignCertInstaller returned code {result.ReturnCode}"));
            Console.WriteLine($"Standard out was: {string.Join("\r\n", result.ProcessOutput.StandardOutput)}");
            Console.WriteLine($"Standard error was: {string.Join("\r\n", result.ProcessOutput.StandardError)}");

            var parsedReturn = SignerReturnCode.UnknownError;

            if(!Enum.TryParse(result.ReturnCode.Value.ToString(CultureInfo.InvariantCulture), out parsedReturn))
            {
                parsedReturn = SignerReturnCode.UnknownError;
            }
            return parsedReturn;            
        }
    }
}
