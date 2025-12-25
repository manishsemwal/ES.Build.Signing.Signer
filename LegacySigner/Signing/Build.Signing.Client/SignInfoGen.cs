// ----------------------------------------------------------------------------------------
// <copyright file="AuthenticodeSignCommand.cs" company="Microsoft">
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
    using Autofac;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Command to perform authenticode signing.
    /// </summary>
    [Command(
        "signinfogen",
        BriefUsage = "Generate a .signinfo file for a FCIB file\n" +
                "signinfogen [-binaryid <value>] -f <File to generate .signinfo file for>]",
        BriefDescription = "Generate a .signinfo file for a FCIB file.",
        GeneralInformation = "Generate a .signinfo file for a FCIB file.",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class SignInfoGenCommand : Command
    {

        private static string BuildingDatt = "BUILDINGINDATT";
        /// <summary>
        /// The files command line option.
        /// </summary>
        private const string FilesOption = "f";

        /// <summary>
        /// String that represents the binary id to be applied in signing operations
        /// </summary>
        private const string BinaryIdOption = "binaryid";

        /// <summary>
        /// The input file command line option.
        /// </summary>
        private const string InputFileOption = "i";

        /// <summary>
        /// The actual list of files to sign.
        /// </summary>
        private List<string> actualFiles = new List<string>();

        /// <summary>
        /// Initializes a new instance of the <see cref="SignInfoGenCommand"/> class.
        /// </summary>
        public SignInfoGenCommand()
        {
            this.Files = new StringCollection();
        }

        /// <summary>
        /// Gets or sets the files to sign.
        /// </summary>
        [Option(SignInfoGenCommand.FilesOption, OptionValueType.ValueRequired,
                Description = SignInfoGenCommand.FilesOption + ": The file to generate .siginfo file for.",
                IsMultipleValue = true,
                CollectionType = typeof(string))]
        public StringCollection Files { get; private set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(SignInfoGenCommand.BinaryIdOption, OptionValueType.ValueOptional,
            Description = SignInfoGenCommand.BinaryIdOption + ": Binary Id used in signing commands.")]
        public string BinaryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
        /// </summary>
        [Option(SignInfoGenCommand.InputFileOption, OptionValueType.NoValue,
            Description = SignInfoGenCommand.InputFileOption + ": If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
        public bool InputFile { get; set; }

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

                    this.ReturnCode = this.GenFcibSignInfo() ? 0 : 1;
                    if (this.ReturnCode != 0)
                    {
                        Trace.TraceError("Signer.exe failed to generate all signinfo files.");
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
        /// Signs the files according to the scenario description.
        /// </summary>
        /// <returns>True if the signing was successful, false otherwise.</returns>
        private bool GenFcibSignInfo()
        {
            bool returnValue = true;

            if (!this.InputFile)
            {
                this.actualFiles.AddRange(this.Files.Cast<string>());
            }
            else
            {
                foreach (string file in this.Files)
                {
                    this.actualFiles.AddRange(LongFile.ReadAllLines(file).Where(line => !string.IsNullOrWhiteSpace(line)));
                }
            }

            for(int index = 0; index < actualFiles.Count; index++)
            {
                actualFiles[index] = LongPath.GetFullPath(actualFiles[index]);
            }

            string buildingDattInitialValue = Environment.GetEnvironmentVariable(BuildingDatt);
            try
            {
                Environment.SetEnvironmentVariable(BuildingDatt, "signinfogen");

                foreach (string file in actualFiles)
                {
                    if (!LongFile.Exists(file))
                    {
                        Trace.TraceError("Unable to find file:" + file);
                        returnValue = false;
                        continue;
                    }

                    IContainer container = ClientBuilder.GetClientContainer().Build();
                    ISignInfoFactory signInfoFactory = container.Resolve<ISignInfoFactory>();

                    SignInfo signInfo = signInfoFactory.CreateSignInfo(
                        file,
                        this.BinaryId,
                        string.Empty,
                        "SignInfoGen",
                        SigningType.TestSignOnly
                        );

                    signInfo.SignInfoFileName = LongPath.ChangeExtension(LongPath.Combine(LongPath.GetDirectoryName(file), LongPath.GetFileName(signInfo.SignInfoFileName)),
                        "fcib.signinfo");
                    signInfo.Write();
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(BuildingDatt, buildingDattInitialValue);
            }

            return returnValue;
        }
    }
}
