// ----------------------------------------------------------------------------------------
// <copyright file="TestCertificatesCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable CollectionNeverUpdated.Global
namespace Microsoft.Build.Signing.Client
{
    using System.Diagnostics;
    using Autofac;
    using Common.OsgTools;
    using Microsoft.Build.Signing;

    /// <summary>
    /// Command that performs functions for the test-certificates and their password
    /// </summary>
    [Command(
        "testcertificates",
        BriefUsage = "Specify one of the following commands\n" +
                "   testcertificates -" + GenerateRequestFilesOption + " -" + RequestFolderOption + " <Path to the folder the request files will be located in>\n" +
                "   testcertificates -" + UpdateCertificatesOption + " -" + CertificateFilesFolderOption + " <Path to the folder containing the .cer files>\n" +
                "   testcertificates -" + GenerateNewPasswordOption + "\n" +
                "   testcertificates -" + AddPasswordUserOption + " -" + PublicKeyOption + " <Path to the public key (.cer file) for the new user>\n",
        BriefDescription = "Functions for the test-certificates and their password",
        GeneralInformation = "Functions for the test-certificates and their password",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - ReSharper doesn't understand the usage pattern for classes derived from Command
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class TestCertificatesCommand : Command
    {
        /// <summary>
        /// The generaterequestfiles command line option
        /// </summary>
        private const string GenerateRequestFilesOption = "generaterequestfiles";

        /// <summary>
        /// The requestfolder command line option
        /// </summary>
        private const string RequestFolderOption = "requestfolder";

        /// <summary>
        /// The updatecertificates command line option
        /// </summary>
        private const string UpdateCertificatesOption = "updatecertificates";

        /// <summary>
        /// The certificatefilesfolder command line option
        /// </summary>
        private const string CertificateFilesFolderOption = "certificatefilesfolder";

        /// <summary>
        /// The generatenewpassword command line option
        /// </summary>
        private const string GenerateNewPasswordOption = "generatenewpassword";

        /// <summary>
        /// The addpassworduser command line option
        /// </summary>
        private const string AddPasswordUserOption = "addpassworduser";

        /// <summary>
        /// The publickey command line option
        /// </summary>
        private const string PublicKeyOption = "publickey";

        /// <summary>
        /// Gets or sets a value indicating whether to generate the certificate request files
        /// </summary>
        [Option(GenerateRequestFilesOption, OptionValueType.NoValue, Description = GenerateRequestFilesOption + ": Generate the test-certificate request files")]
        public bool GenerateRequestFiles { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to update the certificate files
        /// </summary>
        [Option(UpdateCertificatesOption, OptionValueType.NoValue, Description = UpdateCertificatesOption + ": Updates the test-certificates using the .cer files in the folder given by " + CertificateFilesFolderOption)]
        public bool UpdateCertificates { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to generate a new password
        /// </summary>
        [Option(GenerateNewPasswordOption, OptionValueType.NoValue, Description = GenerateNewPasswordOption + ": Generate a new password for the test-certificates and update it across the users")]
        public bool GenerateNewPassword { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to add a new password user
        /// </summary>
        [Option(AddPasswordUserOption, OptionValueType.NoValue, Description = AddPasswordUserOption + ": Add a new password user")]
        public bool AddPasswordUser { get; set; }

        /// <summary>
        /// Gets or sets the folder the request files will be located in
        /// </summary>
        [Option(RequestFolderOption, OptionValueType.ValueOptional, Description = RequestFolderOption + ": The folder where the request files will be located")]
        public string RequestFolder { get; set; }

        /// <summary>
        /// Gets or sets the folder containing the new certificate files
        /// </summary>
        [Option(CertificateFilesFolderOption, OptionValueType.ValueOptional, Description = CertificateFilesFolderOption + ": The folder containing the new certificate files")]
        public string CertificateFilesFolder { get; set; }

        /// <summary>
        /// Gets or sets the path to the public key of the new password user
        /// </summary>
        [Option(PublicKeyOption, OptionValueType.ValueOptional, Description = PublicKeyOption + ": The path to a public key (.cer file) for the new user")]
        public string PublicKey { get; set; }

        /// <summary>
        /// OnRun implementation
        /// </summary>
        protected override void OnRun()
        {
            using (CommandTraceListener commandTraceListener = new CommandTraceListener(Output, Error))
            {
                Trace.Listeners.Add(commandTraceListener);

                // We only allow one command to run at a time
                if(!(GenerateRequestFiles ^ UpdateCertificates ^ GenerateNewPassword ^ AddPasswordUser))
                {
                    Trace.TraceError("Specify one and only one command to run");
                    return;
                }

                IContainer container = ClientBuilder.GetClientContainer().Build();
                CertificateUpdater updater = container.Resolve<CertificateUpdater>();
                ITestCertificatePasswordProvider testCertificatePasswordProvider = container.Resolve<ITestCertificatePasswordProvider>();

                if(GenerateRequestFiles)
                {
                    updater.GenerateCertificateRequests(RequestFolder);
                }
                if(UpdateCertificates)
                {
                    updater.UpdateCertificateFiles(CertificateFilesFolder);
                }

                if(GenerateNewPassword)
                {
                    testCertificatePasswordProvider.GenerateNewPasswordAndUpdateFiles();
                }
                if(AddPasswordUser)
                {
                    testCertificatePasswordProvider.AddPasswordUser(PublicKey);
                }
            }
        }
    }
}