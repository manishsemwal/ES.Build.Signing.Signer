// ----------------------------------------------------------------------------------------
// <copyright file="SnPolicyCheck.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Diagnostics;
    using System.Linq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Globalization;
    using Autofac;

    /// <summary>
    /// Command to perform verification that a set of StrongName bypass rules exist for 32 bit and optionally 64 bit CLR.
    /// </summary>
    [Command(
        "snpolicycheck",
        BriefUsage = "Update the strongname signing policys",
        BriefDescription = "Update the strongname signing policys",
        GeneralInformation = "Update the strongname signing policys",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class SnPolicyCheck : Command
    {
        /// <summary>
        /// String that indicates there is a specified test public key on a StrongName bypass rule
        /// </summary>
        private const string TestPublicKey = "Test public key is";

        /// <summary>
        /// The public key token command line option.
        /// </summary>
        private const string PublicKeyTokenOption = "pkt";

        /// <summary>
        /// The 64 bit command line option.
        /// </summary>
        private const string Enable64BitOption = "64";

        /// <summary>
        /// Initializes a new instance of the <see cref="SnPolicyCheck"/> class.
        /// </summary>
        public SnPolicyCheck() { }

        /// <summary>
        /// Gets or sets a semi-colon delimited set of public key tokens to verify.
        /// </summary>
        [Option(SnPolicyCheck.PublicKeyTokenOption, OptionValueType.ValueRequired,
            Description = SnPolicyCheck.PublicKeyTokenOption + ": space delimited set of public key tokens to set policy for.")]
        public string PublicKeyTokens { get; set; }

        /// <summary>
        /// Gets or sets if 64 bit bypass rules need to be processed
        /// </summary>
        [Option(SnPolicyCheck.Enable64BitOption, OptionValueType.NoValue,
            Description = SnPolicyCheck.Enable64BitOption + ": add to enable 64 bit rule processing")]
        public bool Enable64Bit { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            using (CommandTraceListener commandTraceListener = new CommandTraceListener(this.Output, this.Error))
            {
                try
                {
                    Trace.Listeners.Add(commandTraceListener);

                    this.ReturnCode = CheckSnBypassPolicies() ? 0 : 1;
                    if (this.ReturnCode != 0)
                    {
                        Trace.TraceError("Signer.exe failed to verify and update StrongName signing bypass rules.");
                    }
                }
                finally
                {
                    Trace.Flush(); // Flush the trace to ensure that the AuthenticodeSigner logging is written.
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }

        /// <summary>
        /// Checks the provided strongname bypass policies and drives updates to policies that are not
        /// configured as requested.
        /// </summary>
        /// <returns>True if the signing was successful, false otherwise.</returns>
        private bool CheckSnBypassPolicies()
        {
            List<string> failedCommands = new List<string>();
            IContainer container = ClientBuilder.GetClientContainer().Build();
            ISigningToolsPathProvider snPathProvider = container.Resolve<ISigningToolsPathProvider>();
            IUrtRunPathProvider urtRunPathProvider = container.Resolve<IUrtRunPathProvider>();

            CheckPolicies(urtRunPathProvider.UrtRunToolPath(), snPathProvider.SnToolPath("4.0"), ref failedCommands);
            if (Enable64Bit)
            {
                CheckPolicies(urtRunPathProvider.UrtRun64ToolPath(), snPathProvider.Sn64ToolPath("4.0"), ref failedCommands);
            }

            if (failedCommands.Any())
            {
                Trace.TraceError("Failed to run the follow commands to update StrongName bypass rules:");
                foreach (var command in failedCommands)
                {
                    Trace.TraceError("  " + command);
                }
                Trace.TraceError("These command(s) need to be run as an Administrator");
                return false;
            }

            return true;
        }

        private void CheckPolicies(string urtRunCmd, string snTool, ref List<string> failedCommands)
        {
            IContainer container = ClientBuilder.GetClientContainer().Build();
            IProcessExecutor processExecutor = container.Resolve<IProcessExecutor>();

            var snBypassListOutput = processExecutor.Execute(null, urtRunCmd, $"4.0 {snTool} -Vl");
            var snBypassListOutputArray = snBypassListOutput.ProcessOutput.StandardOutput.ToArray();
            List<string> snBypassUpdateTokens = new List<string>();

            foreach (var token in PublicKeyTokens.Split(';'))
            {
                TokenSearch(token, snBypassListOutputArray, ref snBypassUpdateTokens);
            }
            if (snBypassUpdateTokens.Any())
            {
                UpdateBypassRules(snBypassUpdateTokens, urtRunCmd, snTool, ref failedCommands);
            }
        }

        private static void UpdateBypassRules(List<string> updateTokens, string urtRunCmd, string snTool, ref List<string> failedCommands)
        {
            IContainer container = ClientBuilder.GetClientContainer().Build();
            IProcessExecutor processExecutor = container.Resolve<IProcessExecutor>();

            if (updateTokens.Any())
            {
                Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "Updating {0} StrongName signing bypass rules", updateTokens.Count));
            }
            foreach(var token in updateTokens)
            {
                // remove any existing rules. sn.exe is funny in that it will error if the rule does not exist
                processExecutor.Execute(null, urtRunCmd, $"4.0 {snTool} -Vu {token}");

                var processOutput = processExecutor.Execute(null, urtRunCmd, $"4.0 {snTool} -Vr *,{token}");
                if(!processOutput.Succeeded)
                {
                    failedCommands.Add(processOutput.Command + " " + processOutput.Arguments);
                }
            }
        }

        private static void TokenSearch(string token, string[] output, ref List<string> snBypassUpdateTokens)
        {
            int index;
            for (index = 0; index < output.Length; index++)
            {
                if (-1 != output[index].IndexOf(token, StringComparison.OrdinalIgnoreCase))
                {
                    if ((index + 1 < output.Length) && (-1 != output[index + 1].IndexOf(TestPublicKey, StringComparison.OrdinalIgnoreCase)))
                    {
                        // We don't want any test public keys set
                        snBypassUpdateTokens.Add(token);
                    }
                    // Exit loop as we've found the token we needed
                    return;
                }
            }
            if (index == output.Length)
            {
                snBypassUpdateTokens.Add(token);
            }
            return;
        }
    }
}
