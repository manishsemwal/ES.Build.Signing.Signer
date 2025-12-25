// <copyright file="SignCertInstaller.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using ES.Build.Signing.SignCertInstaller.Extensions;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Telemetry;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using TDK;

/// <summary>
/// A tool for installing certificates
/// </summary>
public static class SignCertInstallerMain
{
#pragma warning disable CS0618 // Type or member is obsolete
    private static readonly string HelpString = FormattableString.Invariant(@$"
*** SignCertInstaller ***
A tool for downloading and installing certificates from Azure Key Vaults.

Usage:
    SignCertInstaller.exe [/<FlagName>=value]
    or SignCertInstaller.exe [/<FlagName> value]

    Do not use -FlagName is it will be ignored.

Required flags:
    Either
        /{nameof(AppSettings.Request)} - The paths to a Request Configuration JSON file that specifies which key vaults to use, what certs or secrets to install, and where to put them. If running with {nameof(AppSettings.Action)}={nameof(CertAction.Clean)}
, the target files will be deleted.
    Or
        /{nameof(AppSettings.KeyVaultSetsConfiguration)} - The paths to a legacy Key Vault Sets Configuration JSON file. The JSON files for the default Windows ES configurations are included in the SignCertInstaller folder.

Actions
    /
#pragma warning restore CS0618 // Type or member is obsolete
{nameof(AppSettings.Action)} - (Default = 'Install') Specifies which action SignCertInstaller will take with the certificates it finds. Valid values are:
        /{nameof(CertAction.Install)} - Installs certificates from key vault if not already installed or if the installed version is stale.
        /{nameof(CertAction.Reinstall)} - Removes installed certificates and replaces them with the versions from key vault without checking for staleness.
        /{nameof(CertAction.Clean)} - Uninstalls leaf node certificates that match those in key vault. Suitable for resetting machine state after a build.
        /{nameof(CertAction.DeepClean)} - Uninstalls certificates that match those in key vault, including roots and intermediates. Should only be used for test purposes as it may destabilize the machine.

Authentication options
    /{nameof(AppSettings.TenantName)} : The tenant hosting the signing keyvaults
    By stored certificate: Use a stored request certificate to authenticate to Active Directory. This certificate must be pre-installed, and all three of the following flags provided:
        /{nameof(AppSettings.AuthCertSubjectName)} : The subject name of the certificate
        /{nameof(AppSettings.AuthCertStoreName)} : The storename of where the certificate is installed
        /{nameof(AppSettings.AuthCertStoreLocation)} : The storelocation of where the certificate is installed

    By Azure ARC ID: Use the Azure ARC identity of the host machine to authenticate to key vault. The host machine must have an existing ARC identity, and that identity must be explicitly given access to each key vault. Required flags:
        /{nameof(AppSettings.UseAzureARC)} - 'true' to use the local machine's Azure ARC identity instead of the current user and authentication certificate. 'false' by default.
        /{nameof(AppSettings.TenantID)} - The ID of the Azure tenant where the target key vaults reside.

    By user account: If you do not supply a valid stored certificate or Azure ARC information, SignCertInstaller will attempt to install certificates as the current user.

Utility options
    /{nameof(AppSettings.OfficialBuild)} - 'true' if running in an automated/official build. 'false', or default, to run in IC mode. Note that when running in IC mode you may be prompted for multi-factor authentication.
    /{nameof(AppSettings.ReinstallCerts)} - (deprecated) Sets /Action to 'Reinstall'
    /{nameof(AppSettings.Verbose)} - 'true' to enable verbose output. 'false' by default.
    /{nameof(AppSettings.LogPath)} - Specifies a file or folder to write log information to. If the path does not end in '.txt' or '.log' it will be interpreted as a folder and the file name will be set to 'SignCertInstaller.log'. If not set, no log file will be written.
    /{nameof(AppSettings.WhatIf)} - Writes telemetry and console output but does not actually install or remove any certificates from the machine.
    /{nameof(AppSettings.OverrideRequestConfigAuthSettings)} - 'true' will override the request config file auth settings with command line args.
    /{nameof(AppSettings.SaveDebugTelemetry)} - flag for saving debug telemetry (up to 4 kb per instance)
");
#pragma warning restore CS0618


#pragma warning disable CA1506
#pragma warning disable CA1031 // Do not catch general exception types
    /// <summary>
    /// Main entry point
    /// </summary>
    [RequiresUnreferencedCode("Initializer.SetAppSettings(string[]) has this tag, so we need this tag (annoyingly)")]
    public static int Main(string[] args)
    {
        Encoding oldOutputEncoding = Console.OutputEncoding;
        ArgumentNullException.ThrowIfNull(args, nameof(args));

        try
        {
            Console.OutputEncoding = Encoding.UTF8;

            string commandLine = string.Join(" ", args);
            Initializer.SetAppSettings(args);

            using ITelemetryContext telemetryContext = TelemetryContext.Instance;
            using var w = telemetryContext.WatchMethod(
            [
                new KVP("CommandLine", commandLine)
            ]);

            ReturnCode returnCode = ReturnCode.Success;

            try
            {
                string? response = Initializer.ValidateArgs(args);
                if (response is not null)
                {
                    if (response is Initializer.PrintHelp)
                    {
                        SCILogger.Instance.Write(HelpString);
                        returnCode = ReturnCode.Success;
                    }
                    else
                    {
                        SCILogger.Instance.Error(response);
                        returnCode = ReturnCode.BadCommandLine;
                    }
                }
                else
                {
                    OperationRouter router = new();
                    returnCode = router.RouteWorkAsync()
                        .ConfigureAwait(false)
                        .GetAwaiter().GetResult();

                    if (!returnCode.IsSuccess())
                    {
                        SCILogger.Instance.Error(FormattableString.Invariant($"SignCertInstaller with session_Id:{telemetryContext.Workflow.WorkflowId} failed with return code '{returnCode}', please see {AppSettings.Instance.OsgWiki} for assistance."));
                    }
                    else
                    {
                        SCILogger.Instance.Write(FormattableString.Invariant($"SignCertInstaller with session_Id:{telemetryContext.Workflow.WorkflowId} succeeded with return code '{returnCode}'"));
                    }
                }
            }
            catch (Exception e)
            {
                telemetryContext.Failed(e);
                return e.HResult;
            }
            finally
            {
                // emit summary before exit
                telemetryContext.Summary(new SignCertInstallerSummary(returnCode, commandLine));
            }

            return ((int)returnCode);
        }
        catch (Exception ex)
        {
            string prefix = $"SignCertInstaller : ERROR SCI0x{ex.HResult:X}: ";
            Console.Error.WriteLine($"🛑 {prefix}Failed during initialization");
            foreach (string line in ex.ToString().Split(Environment.NewLine))
            {
                Console.Error.WriteLine($"🛑 {prefix}{line}");
            }
            return ex.HResult;
        }
        finally
        {
            Console.OutputEncoding = oldOutputEncoding;
        }
    }
}
#pragma warning restore CA1031 // Do not catch general exception types
#pragma warning restore CA1506
