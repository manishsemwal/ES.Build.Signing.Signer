// ---------------------------------------------------------------------------
// <copyright file="BootstrapCertsSummary.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Telemetry;

public class BootstrapCertsSummary : ISummary
{
    ///<inheritdoc/>
    public bool IsSuccess => ReturnCode == 0;

    ///<inheritdoc/>
    public ExitReason Reason { get; set; }

    ///<inheritdoc/>
    public int ReturnCode { get; }

    ///<inheritdoc/>
    public IEnumerable<KVP> ToContext()
    {
        yield return new KVP(nameof(ReturnCode), ReturnCode.ToString());

        string message = ExitMessage.TryGetValue(Reason, out string? msg) ? msg : "Unknown exit reason.";
        yield return new KVP(nameof(ExitReason), Reason.ToString());
        yield return new KVP(nameof(ExitMessage), message);
    }

    ///<inheritdoc/>
    public IEnumerable<MVP> ToMetrics()
    {
        yield return new MVP(FormattableString.Invariant($"{nameof(ReturnCode)} {ReturnCode}"), 1.0);
    }

    /// <summary>
    /// Creates a BoostrapCertsSummery object to send to AppInsights. Also writes a statement to console.
    /// </summary>
    /// <param name="reason">The reason for exiting the program</param>
    /// <param name="result">An integer result code</param>
    public BootstrapCertsSummary(ExitReason reason, int result)
    {
        Reason = reason;
        ReturnCode = result;
    }

    // TODO: Find a better way to get this output onto the console
    private static readonly Dictionary<ExitReason, string> ExitMessage = new()
    {
        { ExitReason.Success, "Certificates installed successfully." },
        { ExitReason.CleanSuccess, "Certificates removed successfully." },
        { ExitReason.InvalidUserConfig, "The specified user config file could not be loaded." },
        { ExitReason.NoValidBuildConfig, "No valid build config file could be found or loaded." },
        { ExitReason.PolicyNoSigning, "Signing policy is set to 'NoSigning'." },
        { ExitReason.ErrorNotElevated, "BootstrapCerts must be run from an elevated command prompt to access the LocalMachine store." },
        { ExitReason.SCI_Error, "Error in SignCertInstaller." },
        { ExitReason.SCI_NotFound, "SignCertInstaller not found." },
    };
}
