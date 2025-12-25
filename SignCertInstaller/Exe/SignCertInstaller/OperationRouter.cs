// <copyright file="OperationRouter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller;

using System;
using System.Globalization;
using System.Threading.Tasks;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Types;

/// <summary>
/// A class for routing the different SignCertInstaller operations (Setup, Upload, etc)
/// </summary>
internal sealed class OperationRouter
{
    private AppSettings AppSettings { get; }
    private IScenarioHandler CertificateSetup { get; }
    private ISCILogger Log { get; }
    private ITelemetryContext TelemetryContext { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationRouter"/> class.
    /// </summary>
    public OperationRouter(
        AppSettings? appSettings = null,
        IScenarioHandler? certificateSetup = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;

        CertificateSetup = certificateSetup ?? new ScenarioHandler(appSettings);
        Log = logger ?? SCILogger.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
    }

    /// <summary>
    /// Performs operations based on the AppSettings provided
    /// </summary>
    public async Task<ReturnCode> RouteWorkAsync()
    {
        // HResults we use below for error handling instead of string parsing
        const int HR_HANDLE_DISK_FULL = unchecked((int)0x80070027);
        const int HR_DISK_FULL = unchecked((int)0x80070070);
        const int HR_NTE_TEMPORARY_PROFILE = unchecked((int)0x80090024);
        // HResults end

        ReturnCode returnCode = ReturnCode.Success;

        // Activate verbose mode for app if defined in appsettings
        if(AppSettings.Verbose)
        {
            Log.VerboseMode = true;
            Log.Verbose("ℹ️ Verbose mode activated.");
        }

        try
        {
            returnCode = await CertificateSetup.Run().ConfigureAwait(false);
        }
        catch (IOException e) when (e.HResult is HR_HANDLE_DISK_FULL or HR_DISK_FULL)
        {
            Log.Verbose($"🛑 {e.Message}");
            returnCode = ReturnCode.NotEnoughDiskSpace;
        }
        catch (CryptographicException e) when (e.HResult is HR_NTE_TEMPORARY_PROFILE)
        {
            Log.Verbose($"🛑 {e.Message}");
            returnCode = ReturnCode.TemporaryProfile;
        }
        catch (SignCertInstallerException e)
        {
            // These are understood exceptions and don't need stack traces just the message
            Log.Verbose($"🛑 {e.Message}");
            returnCode = ReturnCode.Failure;
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            Log.Error($"🛑 {e}");
            returnCode = ReturnCode.Unknown;
        }
#pragma warning restore CA1031 // Do not catch general exception types


        TelemetryContext.Info("Routing SignCertInstaller Operation",
        [
            new KVP("ReturnCode", ((int)returnCode).ToString(CultureInfo.InvariantCulture)),
        ]);

        return returnCode;
    }
}
