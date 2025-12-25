// ----------------------------------------------------------------------------------------
// <copyright file="StrongNameTestSigner.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Threading.Tasks;
    using Common.OsgTools;
    using Internal.Windows.Tools.Build.Utilities;
    using Microsoft.Build.Signing;
    using Properties;


    /// <summary>
    /// The SN strong name test signer.
    /// </summary>
    public sealed class StrongNameTestSigner : IStrongNameTestSign
    {
        private const string TestStrongNameFile = "TestStrongNameFile";
        private const string TestStrongNameFiles = "TestStrongNameFiles";
        private const int FileCount = 1;

        private IKeyPathProvider KeyPathProvider { get; }
        private IProcessExecutor ProcessExecutor { get; }
        private IStrongNameTestVerifier StrongNameTestVerifier { get; }
        private ISigningTelemetry SigningTelemetry { get; }
        private ISigningToolsPathProvider SnPathProvider { get; }
        private IUrtRunPathProvider UrtRunPathProvider { get; }

        /// <summary>
        /// The URT version.
        /// </summary>
        private string urtVersion;

        /// <summary>
        /// Initializes a new instance of the <see cref="StrongNameTestSigner"/> class.
        /// </summary>
        /// <param name="urtRunCommand">The signer executable.</param>
        /// <remarks>The signer executable does not need to be a full path, as this will be set up by the URT environment.</remarks>
        public StrongNameTestSigner(
            IKeyPathProvider pathProvider,
            IProcessExecutor processExecutor,
            IStrongNameTestVerifier testVerifier,
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider snPathProvider,
            IUrtRunPathProvider urtRunPath)
        {
            KeyPathProvider = pathProvider;
            ProcessExecutor = processExecutor;
            StrongNameTestVerifier = testVerifier;
            SigningTelemetry = signingTelemetry;
            SnPathProvider = snPathProvider;
            UrtRunPathProvider = urtRunPath;
        }

        /// <summary>
        /// Gets or sets the URT version.
        /// </summary>
        public string UrtVersion
        {
            get
            {
                return string.IsNullOrWhiteSpace(urtVersion) ? Settings.Default.DefaultUrtVersion : urtVersion;
            }

            set
            {
                urtVersion = value;
            }
        }

        /// <summary>
        /// Signs the specified files with the provided key.
        /// </summary>
        /// <param name="key">The key to sign the files with.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        /// <remarks>The key is the path to an SNK file to sign the files with.</remarks>
        public bool StrongNameSign(string key, IEnumerable<SignInfo> signInfos)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Key is null or whitespace.", nameof(key));
            }

            string keyPath = KeyPathProvider.GetKeyPath(key);
            if (!LongFile.Exists(keyPath))
            {
                throw new System.IO.FileNotFoundException("Unable to find key file.", keyPath);
            }

            if (signInfos == null)
            {
                throw new ArgumentNullException(nameof(signInfos));
            }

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

            ParallelOptions parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount // Limit the amount of threads to not infinitely spawn threads and cause performance issues.
            };

            var parallelLoopResult = Parallel.ForEach(
                signInfos,
                parallelOptions,
                (signInfo, loopState) =>
                {
                    if (!StrongNameTestVerifier.VerifyFileSigned(signInfo.FileName, UrtVersion))
                    {
                        Trace.TraceInformation("Attempting to strong name sign file '{0}' with key '{1}'...", signInfo.FileName, keyPath);
                        // ReSharper disable once AccessToDisposedClosure - loop runs to completion before closer runs
                        if (!SignFile(keyPath, signInfo.FileName, signInfo.SigningType))
                        {
                            loopState.Break(); // If we failed to sign one of the files, abort signing all of them, as it no longer matters.
                        }
                    }
                    else
                    {
                        Trace.TraceInformation("File '{0}' already has a valid strong name signature. Skipping test sign.", signInfo.FileName);
                    }
                });

            return parallelLoopResult.IsCompleted;
        }

        /// <summary>
        /// Signs the file with the specified key.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <param name="file">The file.</param>
        /// <param name="currentActivity">Activity for event tracing</param>
        /// <returns>True if the file was successfully signed, false otherwise.</returns>
        private bool SignFile(string key, string file, SigningType signingType)
        {
            string lockName = "StrongNameLock" + LongPath.GetFileNameWithoutExtension(key);
            using (ProcessLock keyFileLock = new ProcessLock(lockName))
            {
                try
                {
                    keyFileLock.AcquireLock();

                    var snSignArg = UrtVersion.Equals("1.1") ? "R" : "TS";
                    var args = FormattableString.Invariant($"{UrtVersion} {SnPathProvider.SnToolPath(UrtVersion)} -{snSignArg} {file} {key}");

                    Stopwatch stopWatch = Stopwatch.StartNew();
                    var result = ProcessExecutor.Execute(Tracer.TraceInformation, UrtRunPathProvider.UrtRunToolPath(), args);
                    stopWatch.Stop();

                    SigningTelemetry.WriteSigningToolInvocationTelemetry(
                        SigningTool.Sn,
                        signingType,
                        result.Succeeded,
                        result.ReturnCode,
                        stopWatch.Elapsed,
                        1,
                        1,
                        1,
                        default);

                    if (!result.Succeeded)
                    {
                        Trace.TraceError("StrongName test signing failed for '{0} {1}'", result.Command, result.Arguments);
                        result.ProcessOutput.LogOutput(Tracer.TraceError, Tracer.TraceError);
                    }

                    return result.Succeeded;
                }
                finally
                {
                    keyFileLock.ReleaseLock();
                }
            }
        }
    }
}
