// <copyright file="SnPolicyCheckCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Text;

/// <summary>
/// Command line options to perform verification that a set of StrongName bypass rules exist for 32 bit and optionally 64 bit CLR.
/// </summary>
[Description("Update the strongname signing policies")]
[VerbName("snpolicycheck")]
[SupportSpaceAsOptionValueSeparator]
public sealed class SnPolicyCheckCommand : TelemetryOptionsBase
{
    private readonly ProcessHelper ProcessHelper = new();

    /// <summary>
    /// String that indicates there is a specified test public key on a StrongName bypass rule
    /// </summary>
    private const string TestPublicKey = "Test public key is";

    /// <summary>
    /// Gets or sets a semi-colon delimited set of public key tokens to verify.
    /// </summary>
    [Description("Semi-colon delimited set of public key tokens to set policy for.")]
    [Aliases("pkt")]
    [SplitOn(";")]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? PublicKeyTokens { get; set; }

    /// <summary>
    /// Gets or sets if 64 bit bypass rules need to be processed
    /// </summary>
    [Description("Add to enable 64 bit rule processing.")]
    [Aliases("64")]
    [DefaultValue(false)]
    public bool Enable64Bit { get; set; }

    /// <summary>
    /// Gets or sets if sn policies should be updated.
    /// This option can be set as a build config to skip updating sn policies.
    /// Config entry: signing.tarvalon.skipsnbypass=true
    /// </summary>
    [Description("Flag to skip updating sn policies.")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SkipSnBypass")]
    [DefaultValue(false)]
    public bool SkipSnBypass { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(SnPolicyCheckCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = default;

        if (SkipSnBypass is false)
        {
            try
            {
                if (PublicKeyTokens.IsNullOrEmpty())
                {
                    Log.Error(ErrorCodes.SnPolicyCheckError, $"Option {nameof(PublicKeyTokens)} is null or empty.");
                    returnCode = (int)ErrorCodes.SnPolicyCheckError;
                }
                else
                {
                    returnCode = CheckSnBypassPolicies();

                    if (returnCode != ExitCode_Success)
                    {
                        switch (returnCode)
                        {
                            case (int)ErrorCodes.ERROR_CANCELLED:
                                returnCode = (int)ErrorCodes.RazzleUnattendedElevatedPromptError;
                                Log.Error(ErrorCodes.RazzleUnattendedElevatedPromptError, "Request to elevate was not accepted, please accept the administrator prompt. Signer.exe failed to verify and update StrongName signing bypass rules.");
                                break;
                            default:
                                returnCode = (int)ErrorCodes.SnPolicyCheckError;
                                Log.Error(ErrorCodes.SnPolicyCheckError, $"Signer.exe failed to verify and update StrongName signing bypass rules. Please see {LogConstants.SigningSelfhelpWiki} for help.");
                                break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(SnPolicyCheckCommand)}");
                Log.Exception(ErrorCodes.UnhandledException, e);
                returnCode = (int)ErrorCodes.UnhandledException;
            }
        }
        else
        {
            Log.Info("Skipping sn bypass policy updates.");
        }

        return LogTelemetrySummary(nameof(SnPolicyCheckCommand), exitCode: returnCode);
    }

    /// <summary>
    /// Checks the provided strongname bypass policies and drives updates to policies that are not
    /// configured as requested.
    /// </summary>
    /// <returns>Exit code.</returns>
    private int CheckSnBypassPolicies()
    {
        if (RetryFileHelper.FileExists(CmdExePath) is false)
        {
            Log.Error(ErrorCodes.FileNotFound, $"Unable to find cmd.exe at path: {CmdExePath}");
            return (int)ErrorCodes.SnPolicyCheckError;
        }

        string? sn32Tool = Variables.SnToolPath;
        if (sn32Tool is null || RetryFileHelper.FileExists(sn32Tool) is false)
        {
            Log.Error(ErrorCodes.FileNotFound, $"Unable to find sn.exe at path: {sn32Tool}");
            return (int)ErrorCodes.SnPolicyCheckError;
        }

        string? sn64Tool = Variables.Sn64ToolPath;
        if (sn64Tool is null || RetryFileHelper.FileExists(sn64Tool) is false)
        {
            Log.Error(ErrorCodes.FileNotFound, $"Unable to find 64-bit sn.exe at path: {sn64Tool}");
            return (int)ErrorCodes.SnPolicyCheckError;
        }

        sn32Tool = $"\"{sn32Tool}\"";
        sn64Tool = $"\"{sn64Tool}\"";

        // CheckPolicies with SN
        List<string> sn32UpdateTokens = CheckPolicies(sn32Tool);

        // CheckPolicies with SN64 if Enable64Bit
        List<string> sn64UpdateTokens = Enable64Bit ? CheckPolicies(sn64Tool) : [];

        return sn32UpdateTokens.Count == 0 && sn64UpdateTokens.Count == 0
            ? ExitCode_Success
            : UpdateBypassRules(sn32UpdateTokens, sn32Tool, sn64UpdateTokens, sn64Tool, CmdExePath);
    }

    private List<string> CheckPolicies(string snTool)
    {
        ProcessHelperResult snBypassListOutput = ProcessHelper.Execute(snTool, "-Vl");
        string[] snBypassListOutputArray = [.. snBypassListOutput.AllStandardOutputLines];
        List<string> snBypassUpdateTokens = [];

        foreach (string token in PublicKeyTokens!)
        {
            TokenSearch(token, snBypassListOutputArray, snBypassUpdateTokens);
        }

        return snBypassUpdateTokens;
    }

    private int UpdateBypassRules(List<string> sn32UpdateTokens, string sn32Tool, List<string> sn64UpdateTokens, string sn64Tool, string cmdExePath)
    {
        List<string> snCmds = [];
        if (sn32UpdateTokens.Count != 0)
        {
            AddSnRegistrationCommands(sn32UpdateTokens, sn32Tool, snCmds);
        }

        if (sn64UpdateTokens.Count != 0)
        {
            AddSnRegistrationCommands(sn64UpdateTokens, sn64Tool, snCmds);
        }

        string tempFolderPath = Utilities.GenerateSigningTempTimestampedFolder();
        string tempOutputFile = Path.Combine(tempFolderPath, $"snbypass-{Path.GetRandomFileName()}");
        Log.Info($"Output log: {tempOutputFile}");
        string args = BuildSnPolicyCommandArguments(tempOutputFile, snCmds);

        ProcessHelperResult processOutput = InvokeCmdWithRetry(cmdExePath, args);
        string outputContent = ReadOutputContent(tempOutputFile);
        if (processOutput.Succeeded)
        {
            Log.UpsertToSummary(new KVP("SnPolicyCheckCommandOutput", outputContent));
        }
        else
        {
            KVP[] kvp =
                [
                    new KVP("Sn32BitTokenCommands", string.Join(Environment.NewLine, sn32UpdateTokens.Select(t => StrongNameTokenRegisterCommand(sn32Tool, t)))),
                    new KVP("Sn64BitTokenCommands", string.Join(Environment.NewLine, sn64UpdateTokens.Select(t => StrongNameTokenRegisterCommand(sn64Tool, t)))),
                    new KVP("ConsoleOutput", outputContent),
                    new KVP("ReturnCode", processOutput.ReturnCode.ToString())
                ];

            string errorMessage = processOutput.ReturnCode == (int)ErrorCodes.ERROR_CANCELLED ?
                "These command(s) need to be run as an Administrator. Failed to update StrongName signing bypass rules." :
                "Failed to update StrongName signing bypass rules.";

            Log.Error(ErrorCodes.SnPolicyCheckError, errorMessage, kvp);
        }

        return processOutput.ReturnCode;
    }

    private static string ReadOutputContent(string tempOutputFile)
    {
        string outputContent = "Not available";
        try
        {
            if (RetryFileHelper.FileExists(tempOutputFile))
            {
                outputContent = RetryFileHelper.ReadAllText(tempOutputFile);
            }
        }
        catch (Exception)
        {
            // Ignore exceptions as this is best effort to read the output generated by sn.exe invocations.
        }

        return outputContent;
    }

    private ProcessHelperResult InvokeCmdWithRetry(string cmdExePath, string arguments)
    {
        int attempt = 1;
        const int maxRetryAttempts = 3;
        ProcessHelperResult result;

        do
        {
            result = Variables.IsTest ?
                    ProcessHelper.Execute(cmdExePath, arguments) :
                    ProcessHelper.ExecuteAsAdmin(TimeSpan.FromMinutes(5), cmdExePath, arguments);
            if (result.ReturnCode == (int)ErrorCodes.ERROR_CANCELLED)
            {
                Log.Info($"Attempt #{attempt}. A request to elevate was not accepted, please accept the administrator prompt.");
            }
        } while (result.Succeeded is false && result.ReturnCode == (int)ErrorCodes.ERROR_CANCELLED && ++attempt <= maxRetryAttempts);

        return result;
    }

    private static void AddSnRegistrationCommands(List<string> updateTokens, string snTool, List<string> snCmds)
    {
        KVP[] kvp =
            [
                new KVP("PublicKeyTokens", string.Join(", ", updateTokens)),
                new KVP("SnTool", snTool)
            ];
        Log.Info($"Updating {updateTokens.Count} StrongName signing bypass rules.", kvp);

        snCmds.Add($"echo Output from {snTool} calls:");
        foreach (string token in updateTokens)
        {
            snCmds.Add($"{StrongNameTokenRegisterCommand(snTool, token)}");
        }
    }

    private static string StrongNameTokenRegisterCommand(string snTool, string token)
    {
        return $"{snTool} -Vr *,{token}";
    }

    /// <summary>
    /// Constructs argument string to be passed to the command.
    /// Example:
    /// /c (echo Output from "c:\os\tools\ringed\theways\external\sn\x86\sn.exe" calls:&&"c:\os\tools\ringed\theways\external\sn\x86\sn.exe" -Vr *,31bf3856ad364e35&&"c:\os\tools\ringed\theways\external\sn\x86\sn.exe" -Vr *,7cec85d7bea7798e&&echo Output from "c:\os\tools\ringed\theways\external\sn\x64\sn.exe" calls:&&"c:\os\tools\ringed\theways\external\sn\x64\sn.exe" -Vr *,31bf3856ad364e35&&"c:\os\tools\ringed\theways\external\sn\x64\sn.exe" -Vr *,7cec85d7bea7798e) > "tempOutputFile" 2>&1
    /// </summary>
    /// <param name="tempOutputFile">File to write the command output</param>
    /// <param name="snCmds">List of sn commands to be executed</param>
    /// <returns>Command arg string</returns>
    private static string BuildSnPolicyCommandArguments(string tempOutputFile, List<string> snCmds)
    {
        StringBuilder args = new("/c (");
        StringBuilder snCmdString = new();
        args.Append(snCmdString.AppendJoin("&&", snCmds));
        args.Append($") > \"{tempOutputFile}\" 2>&1");

        return args.ToString();
    }

    private static void TokenSearch(string token, string[] output, List<string> snBypassUpdateTokens)
    {
        for (int index = 0; index < output.Length; index++)
        {
            if (output[index].Contains($"*,{token}", StringComparison.OrdinalIgnoreCase))
            {
                if ((index + 1 < output.Length) && (output[index + 1].Contains(TestPublicKey, StringComparison.OrdinalIgnoreCase)))
                {
                    // We don't want any test public keys set
                    snBypassUpdateTokens.Add(token);
                }
                // Exit loop as we've found the token we needed
                return;
            }
        }

        snBypassUpdateTokens.Add(token);
    }
}