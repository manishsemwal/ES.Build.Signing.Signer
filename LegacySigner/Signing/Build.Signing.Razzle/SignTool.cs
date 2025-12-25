// ----------------------------------------------------------------------------------------
// <copyright file="SignTool.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Autofac;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Threading.Tasks;

    /// <summary>
    /// The SignTool.exe test signer.
    /// </summary>
    public sealed class SignTool : IAuthenticodeTestSign, IAuthenticodeFlightSign
    {
        private const string EkuLookup = "signing.policy.testcert.ekulookup";
        private IProcessExecutor ProcessExecutor { get; }
        private ISigningTelemetry SigningTelemetry { get; }
        private IAuthenticodeEsrpSign AuthenticodeEsrpSign { get; }
        private IThumbprintProvider ThumbprintProvider { get; }
        private IBuildConfigProvider BuildConfigProvider { get; }
        private ILifetimeScope Scope { get; set; }

        public SignTool(
            IProcessExecutor processExec,
            ISigningTelemetry signingTelem,
            IAuthenticodeEsrpSign authenESRP,
            IThumbprintProvider thumbprintProvider,
            IBuildConfigProvider buildConfigProvider,
            ILifetimeScope scope,
            ISigningToolsPathProvider SigningToolsPathProvider
            )
        {
            ProcessExecutor = processExec;
            SigningTelemetry = signingTelem;
            AuthenticodeEsrpSign = authenESRP;
            SignToolPath = SigningToolsPathProvider.SignToolPath();
            VsixSignToolPath = SigningToolsPathProvider.VsixSignToolPath();
            ThumbprintProvider = thumbprintProvider;
            BuildConfigProvider = buildConfigProvider;
            Scope = scope;
        }

        enum FileInUseErrors
        {
            None,
            InUseFoundUser,
            InUseNoUserFound,
        }

        private const int FileInUseRetryDelayInMilliseconds = 250;
        private const int SignToolMaxAttempts = 2;

        /// <summary>
        /// Gets the test signing tool path.
        /// </summary>
        public string SignToolPath { get; }

        /// <summary>
        /// Gets the Vsix signing tool path.
        /// </summary>
        public string VsixSignToolPath { get; }

        /// <summary>
        /// Signs the specified files with the information provided in the scenario handle.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>
        /// True if the files were successfully signed, false otherwise.
        /// </returns>
        /// <remarks>This implementation will test sign the files, as this class handles both test signing and flight signing.</remarks>
        public bool AuthenticodeSign(ScenarioHandle scenarioHandle, IEnumerable<SignInfo> signInfos)
        {
            // Validate inputs
            _ = scenarioHandle ?? throw new ArgumentNullException(nameof(scenarioHandle));
            _ = signInfos ?? throw new ArgumentNullException(nameof(signInfos));

            if (!signInfos.Any())
            {
                Trace.TraceError(string.Format(CultureInfo.InvariantCulture, "No files to sign. Please see '{0}' for help.", Settings.Default.SigningWiki));
                return false;
            }

            var nonExistantFiles = signInfos.Select(signinfo => signinfo.FileName).Where(fileName => !LongFile.Exists(fileName)).ToList();
            if (nonExistantFiles.Any())
            {
                SignerErrors.SGNR0005(Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles));
                return false;
            }

            if (!scenarioHandle.CertificateInfos.Any())
            {
                throw new ArgumentNullException(nameof(scenarioHandle), "The provided ScenarioHandle had no CertificateInfos.");
            }

            // Get the correct signing tool for the scenario
            string toolName = scenarioHandle.Scenario.SigningTool?.ToUpperInvariant() ?? "SIGNTOOL";
            IToolWrapper signingTool = null;
            switch (toolName)
            {
                case "VSIXSIGNTOOL":
                    signingTool = Scope.Resolve<IVsixToolWrapper>();
                    break;
                case "NUGET":
                    signingTool = Scope.Resolve<INugetToolWrapper>();
                    break;
                case "SIGNTOOL":
                    signingTool = Scope.Resolve<ISignToolWrapper>(
                        new NamedParameter("handle", scenarioHandle));
                    break;
                case "COSESIGNTOOL":
                    signingTool = Scope.Resolve<ICoseToolWrapper>();
                    break;
                case "COSESIGNTOOLEMBED":
                    signingTool = Scope.Resolve<ICoseEmbedToolWrapper>();
                    break;
                default:
                    throw new SignerException($"Signing tool {toolName} not recognized for scenario {scenarioHandle.Scenario.Name}");
            }

            bool testSignSuccessful = true;
            Stopwatch testSignStopwatch = Stopwatch.StartNew();
            IOrderedEnumerable<CertificateInfo> certificateInfos =
                scenarioHandle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm);

            // If we need to sign the files with more than one certificate, we need to add an extra flag to subsequent
            // command lines certificates after the first.
            bool additionalSignature = false;
            foreach (CertificateInfo certificateInfo in certificateInfos)
            {
                ParallelOptions parallelOptions = new ParallelOptions
                {
                    // Limit the amount of threads to not infinitely spawn threads and cause performance issues.
                    MaxDegreeOfParallelism = Environment.ProcessorCount
                };

                // Get the cert thumbprint
                if (certificateInfo.Subject == null || certificateInfo.Ekus == null)
                {
                    throw new ArgumentException("Cannot find thumbprint from certificate store. Subject and Ekus cannot be null.");
                }

                string ekuLookup = BuildConfigProvider.GetConfig(EkuLookup, string.Empty);
                string thumbprint = ekuLookup.DefinedAndEqual("enabled") ?
                    ThumbprintProvider.GetThumbprintFromObjectRootFileOrCertStore(certificateInfo, true) :
                    certificateInfo.TestCertificateDetails.Thumbprint; //TODO: This may be redundant because GetThumbprintFromObjectRootFileOrCertStore call sit if there is no thumbprint file. Only keep if there is a reason NOT to check the file.

                if (string.IsNullOrEmpty(thumbprint))
                {
                    throw new ArgumentNullException("Thumbprint field for certificate " +
                        $"{LongPath.GetFileNameWithoutExtension(certificateInfo.XMLFilePath)} is missing in store.");
                }

                signingTool.Prepare(certificateInfo, thumbprint);

                // Process the files to sign for each CertificateInfo
                var parallelLoopResult = Parallel.ForEach(
                    signInfos,
                    parallelOptions,
                    (signInfo, loopState) =>
                    {
                        // Send any thumbprint mismatch telemetry here so we have a message for each affected file.
                        if (!thumbprint.DefinedAndEqual(certificateInfo.TestCertificateDetails.Thumbprint))
                        {
                            SigningTelemetry.WriteThumbprintMismatchTelemetry(signInfo.FileName, scenarioHandle.Scenario.Name, certificateInfo.XMLFilePath, thumbprint, certificateInfo.TestCertificateDetails.Thumbprint);
                        }

                        string args = string.Empty;
                        string toolPath = signingTool.ToolPath;
                        if (!string.IsNullOrWhiteSpace(toolPath))
                        {
                            // Break the command line into the executable path and the arguments so ProcessExecutor.Execute runs correctly.
                            ProcessHelper.CommandLineToExecutablePathAndArgs(toolPath, out toolPath, out args);
                        }
                        string fileArgument = $"{args} {signingTool.GenerateTestSignCommandArguments(signInfo, additionalSignature)}";

                        int attempts = 1;
                        Stopwatch stopWatch = Stopwatch.StartNew();                        
                        var result = ProcessExecutor.Execute(signingTool.TraceFunction, toolPath, fileArgument);
                        stopWatch.Stop();

                        SigningTelemetry.WriteSigningToolInvocationTelemetry(
                            SigningTool.SignTool,
                            signInfo.SigningType,
                            result.Succeeded,
                            result.ReturnCode,
                            stopWatch.Elapsed,
                            1,
                            attempts,
                            SignToolMaxAttempts,
                            default);

                        if (!result.Succeeded)
                        {
                            attempts++;

                            var handleCheckResult = HandleCheckForFile(signInfo.FileName, result.ProcessOutput.StandardError);
                            if (handleCheckResult == FileInUseErrors.InUseNoUserFound)
                            {
                                System.Threading.Thread.Sleep(FileInUseRetryDelayInMilliseconds);

                                stopWatch.Start();
                                result = ProcessExecutor.Execute(signingTool.TraceFunction, signingTool.ToolPath, fileArgument);
                                stopWatch.Stop();

                                SigningTelemetry.WriteSigningToolInvocationTelemetry(
                                    SigningTool.SignTool,
                                    signInfo.SigningType,
                                    result.Succeeded,
                                    result.ReturnCode,
                                    stopWatch.Elapsed,
                                    1,
                                    attempts,
                                    SignToolMaxAttempts,
                                    default);
                            }
                        }

                        if (!result.Succeeded)
                        {
                            Trace.TraceError("Authenticode test signing failed for '{0} {1}' {2}", result.Command, StripPasswordFromArgumentString(result.Arguments), result.ReturnCode.HasValue ?
                                "returned " + result.ReturnCode.Value.ToString(CultureInfo.InvariantCulture) :
                                "process did not start");

                            // Explain an ambiguous VsixSignTool errror code if it comes up
                            if (result.ProcessOutput.StandardError != null && result.ProcessOutput.StandardError.Any(x => x.Contains("8051100f")))
                            {
                                Tracer.TraceError($"\r\nSigner was told to sign the file {signInfo.FileName} with scenario {scenarioHandle.Scenario.Name} but it is not a valid VSIX file.");
                            }

                            // Show console output from the signing tool
                            result.ProcessOutput.LogOutput(Tracer.TraceError, Tracer.TraceError);

                            loopState.Break(); // If we failed to sign one of the files, abort signing all of them, as it no longer matters.
                    }

                        Trace.TraceInformation("Test signing file time: {0} milliseconds for {1}.", stopWatch.ElapsedMilliseconds, StripPasswordFromArgumentString(fileArgument));
                    });

                // Succeed only if the parallel loop didn't break
                if (!parallelLoopResult.IsCompleted)
                {
                    testSignSuccessful = false;
                    break; // If we failed to sign any of the files, abort signing all certificates, as it no longer matters.
                }

                additionalSignature = true;

                signingTool.Cleanup();
            }
            Trace.TraceInformation("Ending test signing : {0} milliseconds.", testSignStopwatch.ElapsedMilliseconds);

            return testSignSuccessful;
        }

        /// <summary>
        /// Thin wrapper for picking signing tooling.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>
        /// True if the files were successfully signed, false otherwise.
        /// </returns>
        public bool AuthenticodeDigestSign(ScenarioHandle scenarioHandle, IEnumerable<SignInfo> signInfos)
        {
            if (scenarioHandle == null)
            {
                throw new ArgumentNullException(nameof(scenarioHandle));
            }

            if (signInfos == null)
            {
                throw new ArgumentNullException(nameof(signInfos));
            }

            return AuthenticodeEsrpSign.AuthenticodeSign(scenarioHandle, signInfos);
        }


        /// <summary>
        /// Determines whether configured to perform flight signing.
        /// </summary>
        /// <returns>True if the environment is configured, false otherwise.</returns>
        [SuppressMessage("Microsoft.Performance", "CA1822", Justification = "Part of interface for testing")]
        public bool IsEnvironmentFlightSignConfigured()
        {
            const string EnvTrueValue = "1";
            string windowsFlightSign = Environment.GetEnvironmentVariable("BUILD_SIGNED_WITH_PRS_FLIGHT_CERT");
            return EnvTrueValue.DefinedAndEqual(windowsFlightSign);
        }

        /// <summary>
        /// For some reason Handle.exe does not produce output when run through ProcessExecutor
        /// without being wrapped in a cmd.exe instance and output pipped to a temp file.
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="errorLines"></param>
        private FileInUseErrors HandleCheckForFile(string fileName, IEnumerable<string> errorLines)
        {
            if (!errorLines.Any(t => t.Contains("The file is being used by another process.")))
            {
                return FileInUseErrors.None;
            }

            var returnValue = FileInUseErrors.InUseNoUserFound;

            //Get the list of all files if the file is part of a group of hardlinks
            var filesToScan = HardlinkSupport.HardlinkSiblings(fileName);

            if (filesToScan.Count != 1)
            {
                Trace.TraceInformation("File '{0}' has hardlink to the following names:'{1}'", fileName, string.Join("', '", filesToScan));
            }

            foreach (var file in filesToScan)
            {

                var result = ProcessExecutor.Execute(
                    Tracer.TraceInformation,
                    Environment.ExpandEnvironmentVariables(@"%OSBuildToolsRoot%\SysInternals\handle.exe"),
                    Environment.ExpandEnvironmentVariables(@"/accepteula /nobanner " + file));

                if (result.Succeeded)
                {
                    if (!result.ProcessOutput.StandardOutput.Contains("No matching handles found."))
                    {
                        returnValue = FileInUseErrors.InUseFoundUser;
                    }
                    Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "Output of handle.exe is:"));
                    result.ProcessOutput.LogOutput(Tracer.TraceInformation, Tracer.TraceInformation);
                }
            }

            return returnValue;
        }

        /// <summary>
        /// Gets the name of the file where a certificate thumbprint is stored.
        /// </summary>
        /// <param name="certificateDetails">A CertificateInfo that specifies the certificate to check.</param>
        /// <returns>The file name</returns>
        public static string GetThumbprintFileName(CertificateInfo certificateDetails)
        {
            var subject = certificateDetails.Subject.ToString();
            var ekus = String.Join("_", certificateDetails.Ekus.Select(eku => eku.EKUType).ToList());
            var fileName = string.Concat(subject, "_", ekus, ".txt");

            return fileName.ToUpperInvariant();
        }

        /// <summary>
        /// Removes the plain text password from an argument string.
        /// </summary>
        /// <param name="text">The argument string.</param>
        /// <returns>The modified string</returns>
        public static string StripPasswordFromArgumentString(string text)
        {
            string[] parts = text?.Split(' ') ?? Array.Empty<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].DefinedAndEqual(@"/p"))
                {
                    parts[i + 1] = @"<PASSWORD>";
                }
            }

            return string.Join(" ", parts);
        }
    }
}
