// ----------------------------------------------------------------------------------------
// <copyright file="AuthenticodeSignCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable MemberCanBePrivate.Global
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
        "authenticode",
        BriefUsage = "Either specify a scenario name, or all three of EKU, algorithm type, and hash type:\n" +
                "authenticode -s <Scenario Name> -f <File to sign, -f can be specified multiple times> [-type <Signing Type>] [-timestamp] [-root <Certificate Root>] [-arch <Architecture Type>] [-skipmarkerchecks] [-binaryid <binary id value>] [-i]\n" +
                "authenticode -eku <EKU Type> -alg <Algorithm Type> -hash <Hash Type> -f <File to sign, -f can be specified multiple times> [-type <Signing Type>] [-timestamp] [-root <Certificate Root>] [-arch <Architecture Type>] [-skipmarkerchecks] [-binaryid <binary id value>] [-i]",
        BriefDescription = "Authenticode signs the specified files, using the specified scenario.",
        GeneralInformation = "Authenticode signs the specified files, using the specified scenario. This performs test signing and release (PRS) signing depending on how the environment is configured." +
                             " The signing options can be overloaded via the optional parameters.",
        AllowNoNameOptions = false)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    public sealed class AuthenticodeSignCommand : Command
    {
        private const string LongPathPrefix = @"\\?\";

        /// <summary>
        /// The scenario command line option.
        /// </summary>
        private const string ScenarioOption = "s";

        /// <summary>
        /// The files command line option.
        /// </summary>
        private const string FilesOption = "f";

        /// <summary>
        /// The signing type command line option.
        /// </summary>
        private const string SigningTypeOption = "type";

        /// <summary>
        /// The EKU type command line option.
        /// </summary>
        private const string EkuTypeOption = "eku";

        /// <summary>
        /// The algorithm type command line option.
        /// </summary>
        private const string AlgorithmTypeOption = "alg";

        /// <summary>
        /// The hash type command line option.
        /// </summary>
        private const string HashTypeOption = "hash";

        /// <summary>
        /// The time stamp command line option.
        /// </summary>
        private const string TimeStampOption = "timestamp";

        /// <summary>
        /// The certificate root command line option.
        /// </summary>
        private const string CertificateRootOption = "root";

        /// <summary>
        /// The architecture command line option.
        /// </summary>
        private const string ArchitectureOption = "arch";

        /// <summary>
        /// A boolean option to skip test signing.  Often needed in the license cases.
        /// </summary>
        private const string SkipTestSignOption = "skiptest";

        /// <summary>
        /// A boolean option to skip test signing.  Often needed in the license cases.
        /// </summary>
        private const string SkipMarkerChecksOption = "skipmarkerchecks";

        /// <summary>
        /// String that represents the binary id to be applied in signing operations.
        /// </summary>
        private const string BinaryIdOption = "binaryid";

        /// <summary>
        /// A boolean option to disable generation of signinfo metadata files.
        /// </summary>
        private const string SkipSigninfoOption = "nosigninfo";

        /// <summary>
        /// The input file command line option.
        /// </summary>
        private const string InputFileOption = "i";

        /// <summary>
        /// The actual list of files to sign.
        /// </summary>
        private readonly List<string> actualFiles = new List<string>();

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthenticodeSignCommand"/> class.
        /// </summary>
        public AuthenticodeSignCommand()
        {
            Files = new StringCollection();
        }

        /// <summary>
        /// Gets or sets the name of the scenario to retrieve certificates for.
        /// </summary>
        [Option(ScenarioOption, OptionValueType.ValueOptional, Description = ScenarioOption + ": The name of the scenario to sign the files with.")]
        public string ScenarioName { get; set; }

        /// <summary>
        /// Gets or sets the files to sign.
        /// </summary>
        [Option(FilesOption, OptionValueType.ValueRequired,
                Description = FilesOption + ": The file to sign. If multiple files need to be signed, specify this option for each file.",
                IsMultipleValue = true,
                CollectionType = typeof(string))]
        // ReSharper disable once CollectionNeverUpdated.Global
        public StringCollection Files { get; }

        /// <summary>
        /// Gets or sets the type of the signing to perform.
        /// </summary>
        [Option(SigningTypeOption, OptionValueType.ValueOptional, Description = SigningTypeOption + ": The type of signing to perform. Defaults to environment configuration.")]
        public string SigningType { get; set; }

        /// <summary>
        /// Gets or sets the type of the EKU.
        /// </summary>
        [Option(EkuTypeOption, OptionValueType.ValueOptional, Description = EkuTypeOption + ": The EKU type to override the default value with. Defaults are application configuration specified.")]
        public string EkuType { get; set; }

        /// <summary>
        /// Gets or sets the type of the algorithm.
        /// </summary>
        [Option(AlgorithmTypeOption, OptionValueType.ValueOptional, Description = AlgorithmTypeOption + ": The algorithm type to override the default value with. Defaults are application configuration specified.")]
        public string AlgorithmType { get; set; }

        /// <summary>
        /// Gets or sets the type of the hash.
        /// </summary>
        [Option(HashTypeOption, OptionValueType.ValueOptional, Description = HashTypeOption + ": The hash type to override the default value with. Defaults are application configuration specified.")]
        public string HashType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(TimeStampOption, OptionValueType.NoValue, Description = TimeStampOption + ": Adds time stamp while signing.")]
        public bool TimeStamp { get; set; }

        /// <summary>
        /// Gets or sets the certificate root.
        /// </summary>
        [Option(CertificateRootOption, OptionValueType.ValueOptional, Description = CertificateRootOption + ": The certificate root to override the default value with. Defaults are application configuration specified.")]
        public string CertificateRoot { get; set; }

        /// <summary>
        /// Gets or sets the architecture.
        /// </summary>
        [Option(ArchitectureOption, OptionValueType.ValueOptional, Description = ArchitectureOption + ": The architecture to override the default value with. Defaults to environment configuration.")]
        public string Architecture { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(SkipTestSignOption, OptionValueType.NoValue, Description = SkipTestSignOption + ": Skips test signing.")]
        public bool SkipTest { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(SkipMarkerChecksOption, OptionValueType.NoValue, Description = SkipMarkerChecksOption + ": Skips marker checks in generated signature.")]
        public bool SkipMarkerChecks { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(BinaryIdOption, OptionValueType.ValueOptional, Description = BinaryIdOption + ": Binary Id used in signing commands.")]
        public string BinaryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
        /// </summary>
        [Option(InputFileOption, OptionValueType.NoValue, Description = InputFileOption + ": If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
        public bool InputFile { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to time stamp while signing.
        /// </summary>
        [Option(SkipSigninfoOption, OptionValueType.NoValue, Description = SkipSigninfoOption + ": Disable .signinfo metadata file generation.")]
        public bool SkipSigninfoGeneration { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            bool name = !string.IsNullOrWhiteSpace(ScenarioName);
            bool overrides = !string.IsNullOrWhiteSpace(EkuType) && !string.IsNullOrWhiteSpace(AlgorithmType) && !string.IsNullOrWhiteSpace(HashType);
            if ((overrides && name) || (!overrides && !name))
            {
                Error.WriteLine("Specify EITHER scenario name, or ALL THREE of EKU type, algorithm type, and hash type. Specifying both or none is not supported.");
                ReturnCode = 1;
            }
            else
            {
                using (CommandTraceListener commandTraceListener = new CommandTraceListener(Output, Error))
                {
                    try
                    {
                        Trace.Listeners.Add(commandTraceListener);

                        ScenarioDescription description;
                        if (name)
                        {
                            description = new ScenarioDescription(ScenarioName);
                        }
                        else
                        {
                            AlgorithmType algorithmType = (AlgorithmType)Enum.Parse(typeof(AlgorithmType), AlgorithmType, ignoreCase: true);
                            HashType hashType = (HashType)Enum.Parse(typeof(HashType), HashType, ignoreCase: true);

                            description = new ScenarioDescription(EkuType, algorithmType, hashType);
                        }

                        description.TimeStamp = TimeStamp;
                        description.CertificateRoot = CertificateRoot;
                        description.Architecture = Architecture;
                        description.SkipTest = SkipTest;
                        description.SkipMarkerChecks = SkipMarkerChecks;
                        description.BinaryId = BinaryId;
                        description.SkipSigninfoGeneration = SkipSigninfoGeneration;

                        ReturnCode = Sign(description) ? 0 : 1;
                        if(ReturnCode != 0)
                        {
                            Trace.TraceError("Signer.exe failed to sign files. Please see {0} for help.", Properties.Settings.Default.SigningSelfhelpWiki);
                        }
                        Trace.TraceInformation("Signer.exe authenticode signing will return exit code '{0}' for files '{1}'.", ReturnCode, string.Join(";", actualFiles));
                    }
                    finally
                    {
                        Trace.Flush(); // Flush the trace to ensure that the AuthenticodeSigner logging is written.
                        Trace.Listeners.Remove(commandTraceListener);
                    }
                }
            }
        }

        /// <summary>
        /// Signs the files according to the scenario description.
        /// </summary>
        /// <param name="description">The scenario description.</param>
        /// <returns>True if the signing was successful, false otherwise.</returns>
        private bool Sign(ScenarioDescription description)
        {
            if (Enum.TryParse(SigningType, ignoreCase: true, result: out SigningType signingType))
            {
                description.SigningType = signingType;
            }

            if (!InputFile)
            {
                actualFiles.AddRange(Files.Cast<string>());
            }
            else
            {
                foreach (var file in Files)
                {
                    actualFiles.AddRange(LongFile.ReadAllLines(file).Where(line => !string.IsNullOrWhiteSpace(line)));
                }
            }

            // CodeSign.Submitter does not support long paths. Oddly packaging tools will take a standard path and user long path format.
            for (int index = 0; index < actualFiles.Count; index++)
            {
                // Remove any prepended \\?\
                if (actualFiles[index].StartsWith(LongPathPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    actualFiles[index] = actualFiles[index].Remove(0, LongPathPrefix.Length);
                }

                // Make sure the file paths are aboslute file paths not relative paths.
                // MsBuild entry path does this for us which is why we do it here and not in the common code.
                actualFiles[index] = LongPath.GetFullPath(actualFiles[index]);
            }

            IContainer container = ClientBuilder.GetClientContainer().Build();

            Stopwatch watch = Stopwatch.StartNew();
            IScenarioHandleFactory scenarioHandleFactory = container.Resolve<IScenarioHandleFactory>();
            ScenarioHandle handle = scenarioHandleFactory.Create(description);
            
            AuthenticodeSigner authenticodeSigner = container.Resolve<AuthenticodeSigner>();
            bool returnValue = authenticodeSigner.Sign(handle, actualFiles);

            watch.Stop();

            ISigningTelemetry signingTelemetry = container.Resolve<ISigningTelemetry>();
            signingTelemetry.WriteSigningOperationTelemetry(actualFiles, handle.SigningType, handle.Scenario.Name, returnValue, watch.Elapsed);

            return returnValue;
        }
    }
}