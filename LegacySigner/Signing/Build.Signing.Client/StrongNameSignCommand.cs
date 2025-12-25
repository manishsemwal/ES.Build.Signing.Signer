// ----------------------------------------------------------------------------------------
// <copyright file="StrongNameSignCommand.cs" company="Microsoft">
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
    using Microsoft.Build.Signing.Client.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Command to perform strong name signing.
    /// </summary>
    [Command(
        "strongname",
        BriefUsage = "strongname -f <File to sign, -f can be specified multiple times> [-type <Signing Type>] [-u <URT version>] [-k <Key Name>] [-i]",
        BriefDescription = "Strong name signs the specified files.",
        GeneralInformation = "Strong name signs the specified files. This performs test signing and release (PRS) signing depending on how the environment is configured." +
                             " The signing options can be overloaded via the optional parameters.",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class StrongNameSignCommand : Command
    {
        /// <summary>
        /// The files command line option.
        /// </summary>
        private const string FilesOption = "f";

        /// <summary>
        /// The URT version command line option.
        /// </summary>
        private const string UrtOption = "u";

        /// <summary>
        /// The key path command line option.
        /// </summary>
        private const string KeyOption = "k";

        /// <summary>
        /// The signing type command line option.
        /// </summary>
        private const string SigningTypeOption = "type";

        /// <summary>
        /// The input file command line option.
        /// </summary>
        private const string InputFileOption = "i";

        /// <summary>
        /// The actual list of files to sign.
        /// </summary>
        private readonly List<string> actualFiles = new List<string>();

        /// <summary>
        /// Initializes a new instance of the <see cref="StrongNameSignCommand"/> class.
        /// </summary>
        public StrongNameSignCommand()
        {
            Files = new StringCollection();
        }

        /// <summary>
        /// Gets or sets the files to sign.
        /// </summary>
        [Option(FilesOption, OptionValueType.ValueRequired,
                Description = FilesOption + ": The file to sign. If multiple files need to be signed, specify this option for each file.",
                IsMultipleValue = true,
                CollectionType = typeof(string))]
        public StringCollection Files { get; private set; }

        /// <summary>
        /// Gets or sets the type of the signing to perform.
        /// </summary>
        [Option(SigningTypeOption, OptionValueType.ValueOptional, Description = SigningTypeOption + ": The type of signing to perform. Defaults to environment configuration.")]
        public string SigningType { get; set; }

        /// <summary>
        /// Gets or sets the URT version.
        /// </summary>
        [Option(UrtOption, OptionValueType.ValueOptional, Description = UrtOption + ": The URT version to perform the signing for. Defaults are application configuration specified.")]
        public string UrtVersion { get; set; }

        /// <summary>
        /// Gets or sets the name of the key to use for test signing.
        /// </summary>
        [Option(KeyOption, OptionValueType.ValueOptional, Description = KeyOption + ": The name of the key to use for test signing. Defaults are application configuration specified.")]
        public string Key { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
        /// </summary>
        [Option(InputFileOption, OptionValueType.NoValue, Description = InputFileOption + ": If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
        public bool InputFile { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            using (CommandTraceListener commandTraceListener = new CommandTraceListener(Output, Error))
            {
                try
                {
                    Trace.Listeners.Add(commandTraceListener);

                    SigningType? signingType = null;
                    SigningType parsedSigningType;
                    if (Enum.TryParse(SigningType, ignoreCase: true, result: out parsedSigningType))
                    {
                        signingType = parsedSigningType;
                    }

                    string key = string.IsNullOrWhiteSpace(Key) ? Settings.Default.DefaultKey : Key;

                    if (!InputFile)
                    {
                        string[] commandFiles = new string[Files.Count];
                        Files.CopyTo(commandFiles, 0); // StringCollection is not an IEnumerable<string>, and CopyTo only takes in an array.
                        actualFiles.AddRange(commandFiles);
                    }
                    else
                    {
                        foreach (string file in Files)
                        {
                            actualFiles.AddRange(LongFile.ReadAllLines(file).Where(line => !string.IsNullOrWhiteSpace(line)));
                        }
                    }

                    IContainer container = ClientBuilder.GetClientContainer().Build();
                    StrongNameSigner signer = container.Resolve<StrongNameSigner>();
                    ReturnCode = signer.Sign(signingType, key, UrtVersion, actualFiles) ? 0 : 1;
                    if (ReturnCode != 0)
                    {
                        Trace.TraceInformation("Signer.exe failed to sign files. Please see {0} for help.", Properties.Settings.Default.SigningSelfhelpWiki);
                    }
                    Trace.TraceInformation("Signer.exe strong name signing will return exit code '{0}' for files '{1}'.", ReturnCode, string.Join(";", actualFiles));
                }
                finally
                {
                    Trace.Flush(); // Flush the trace to ensure that the StrongNameSigner logging is written.
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }
    }
}
