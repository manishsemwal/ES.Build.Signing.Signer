//------------------------------------------------------------------------------
// <copyright file="MbsEnvironment.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// <owner current="true" primary="true">Choden Konigsmark (svenkon)</owner>
//------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Class that contains environment settings for mbs tooling.
    /// Additionally, has logging methods.
    ///
    /// This class has to be initialized by either the MSBuild custom task or the executable.
    ///
    /// To add a new environment variable to this class, create a property, and then extend the constructor as well as the InitializeInstance methods.
    /// </summary>
    public sealed class MbsEnvironment
    {
        /// <summary>
        /// The instance
        /// </summary>
        private static MbsEnvironment instance;

        /// <summary>
        /// Gets the instance.
        /// </summary>
        /// <value>
        /// The instance.
        /// </value>
        /// <exception cref="System.InvalidOperationException">instance needs to be initialized first.</exception>
        public static MbsEnvironment Instance
        {
            get
            {
                if (instance == null)
                {
                    throw new InvalidOperationException("Instance needs to be initialized first.");
                }

                return instance;
            }
        }

        /// <summary>
        /// Releases the instance. This is useful for test methods.
        /// </summary>
        public static void ReleaseInstance()
        {
            if (MbsEnvironment.instance != null)
            {
                MbsEnvironment.instance = null;
            }
        }

        /// <summary>
        /// Determines whether this instance is initialized.
        /// </summary>
        /// <returns>True if the instance is initialized.</returns>
        public static bool IsInitialized()
        {
            return MbsEnvironment.instance != null;
        }

        /// <summary>
        /// Initializes the instance.
        /// </summary>
        /// <param name="debug">if set to <c>true</c> debug mode.</param>
        /// <param name="sourceRoot"></param>
        /// <param name="binaryRoot">The binary root.</param>
        /// <param name="objectRoot">The object root.</param>
        /// <param name="objectDirectory">The object directory.</param>
        /// <param name="projectPath">The project path.</param>
        /// <param name="targetSegment">The target segment.</param>
        /// <param name="monoLanguages">The mono languages.</param>
        /// <param name="multiLanguages">The multi languages.</param>
        /// <param name="buildArchitecture"></param>
        /// <param name="langOnly"></param>
        /// <exception cref="System.InvalidOperationException">Instance is already initialized.</exception>
        /// <exception cref="System.ArgumentNullException">binaryTree
        /// or
        /// objectRoot</exception>
        public static void InitializeInstance(bool debug, string sourceRoot, string binaryRoot, string objectRoot, string objectDirectory, string projectPath, string targetSegment, ISet<string> monoLanguages, ISet<string> multiLanguages, string buildArchitecture, string langOnly="false")
        {
            Trace.TraceInformation("Initializing MbsEnvironment.");
            if (MbsEnvironment.instance != null)
            {
                Trace.TraceInformation("Instance:\n{0}", MbsEnvironment.instance);
                throw new InvalidOperationException("Instance is already initialized.");
            }

            if (monoLanguages == null)
            {
                throw new ArgumentNullException("monoLanguages");
            }

            if (multiLanguages == null)
            {
                throw new ArgumentNullException("multiLanguages");
            }

            if (string.IsNullOrWhiteSpace(sourceRoot))
            {
                throw new ArgumentNullException("sourceRoot");
            }

            if (string.IsNullOrWhiteSpace(binaryRoot))
            {
                throw new ArgumentNullException("binaryRoot");
            }

            if (string.IsNullOrWhiteSpace(objectRoot))
            {
                throw new ArgumentNullException("objectRoot");
            }

            if (string.IsNullOrWhiteSpace(objectDirectory))
            {
                throw new ArgumentNullException("objectDirectory");
            }

            if (string.IsNullOrWhiteSpace(projectPath))
            {
                throw new ArgumentNullException("projectPath");
            }

            if (string.IsNullOrWhiteSpace(buildArchitecture))
            {
                throw new ArgumentNullException("buildArchitecture");
            }

            if (targetSegment == null)
            {
                targetSegment = string.Empty;
            }

            MbsEnvironment.instance = new MbsEnvironment(debug, sourceRoot, binaryRoot, objectRoot, objectDirectory, projectPath, targetSegment, monoLanguages, multiLanguages, buildArchitecture, langOnly);
        }

        /// <summary>
        /// Asserts that the MBS environment has been established.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The MbsEnvironment is not established yet. This should be the first MBS task that runs during the build.</exception>
        public static void AssertEnvironmentEstablished()
        {
            if (MbsEnvironment.instance == null)
            {
                throw new InvalidOperationException("The MbsEnvironment is not established yet. This should be the first MBS task that runs during the build if this is part of a MSBuild custom task. If a tool uses this class, it must be initialized before any usage.");
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether this <see cref="MbsEnvironment"/> is debug.
        /// </summary>
        /// <value>
        ///   <c>true</c> if debug; otherwise, <c>false</c>.
        /// </value>
        public bool Debug { get; private set; }

        /// <summary>
        /// Gets or sets the binary tree.
        /// </summary>
        /// <value>
        /// The binary tree.
        /// </value>
        public string BinaryRoot { get; private set; }

        /// <summary>
        /// Gets or sets the object root.
        /// </summary>
        /// <value>
        /// The object root.
        /// </value>
        public string ObjectRoot { get; private set; }

        /// <summary>
        /// Gets the object directory.
        /// </summary>
        /// <value>
        /// The object directory.
        /// </value>
        public string ObjectDirectory { get; private set; }

        /// <summary>
        /// Gets the segment for postbuild.
        /// </summary>
        /// <value>
        /// The segment for postbuild.
        /// </value>
        public string SegmentForPostbuild { get; private set; }

        /// <summary>
        /// Gets the project path.
        /// </summary>
        /// <value>
        /// The project path.
        /// </value>
        public string ProjectPath { get; private set; }

        /// <summary>
        /// Gets the absolute path to the make directory.
        /// </summary>
        /// <value>
        /// The make directory.
        /// </value>
        public string MakeDirectory { get; private set; }

        /// <summary>
        /// Gets the source root relative make directory.
        /// </summary>
        /// <value>
        /// The source root relative make directory.
        /// </value>
        public string SourceRootRelativeMakeDirectory { get; private set; }

        /// <summary>
        /// Gets the target segment.
        /// </summary>
        /// <value>
        /// The target segment.
        /// </value>
        public string TargetSegment { get; private set; }

        /// <summary>
        /// Gets the multi languages.
        /// </summary>
        /// <value>
        /// The multi languages.
        /// </value>
        public ISet<string> MultiLanguages { get; private set; }

        /// <summary>
        /// Gets the mono languages.
        /// </summary>
        /// <value>
        /// The mono languages.
        /// </value>
        public ISet<string> MonoLanguages { get; private set; }

        /// <summary>
        /// Gets the source root directory.
        /// </summary>
        /// <value>
        /// The source root.
        /// </value>
        public string SourceRoot { get; private set; }

        /// <summary>
        /// Gets the build architecture.
        /// </summary>
        /// <value>
        /// The build architecture.
        /// </value>
        public string BuildArchitecture { get; private set; }

        /// <summary>
        /// Gets whether the build is lang-only.
        /// </summary>
        /// <value>
        /// Whether the build is lang-only.
        /// </value>
        public bool LangOnly { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MbsEnvironment" /> class.
        /// </summary>
        /// <param name="debug">if set to <c>true</c> debug mode.</param>
        /// <param name="sourceRoot">The source root.</param>
        /// <param name="binaryRoot">The binary root.</param>
        /// <param name="objectRoot">The object root.</param>
        /// <param name="objectDirectory">The object directory.</param>
        /// <param name="projectPath">The project path.</param>
        /// <param name="targetSegment">The target segment.</param>
        /// <param name="monoLanguages">The mono languages.</param>
        /// <param name="multiLanguages">The multi languages.</param>
        /// <param name="buildArchitecture">The build architecture.</param>
        /// <param name="langOnly">Language only.</param>
        private MbsEnvironment(
            bool debug,
            string sourceRoot,
            string binaryRoot,
            string objectRoot,
            string objectDirectory,
            string projectPath,
            string targetSegment,
            ISet<string> monoLanguages,
            ISet<string> multiLanguages,
            string buildArchitecture,
            string langOnly)
        {
            this.Debug = debug;
            this.SourceRoot = sourceRoot;
            this.BinaryRoot = binaryRoot;
            this.ObjectRoot = objectRoot;
            this.ObjectDirectory = objectDirectory;
            this.TargetSegment = targetSegment ?? string.Empty;
            this.ProjectPath = projectPath;
            this.MakeDirectory = LongPath.GetDirectoryName(this.ProjectPath);
            this.SegmentForPostbuild = targetSegment ?? string.Empty;
            this.MonoLanguages = new HashSet<string>(monoLanguages, StringComparer.OrdinalIgnoreCase);
            this.MultiLanguages = new HashSet<string>(multiLanguages, StringComparer.OrdinalIgnoreCase);
            this.BuildArchitecture = buildArchitecture;
            if(!string.IsNullOrWhiteSpace(langOnly) && string.Compare(langOnly, "true", StringComparison.InvariantCultureIgnoreCase) == 0)
            {
                this.LangOnly = true;
            }
            else
            {
                this.LangOnly = false;
            }

            if (string.IsNullOrWhiteSpace(this.SegmentForPostbuild))
            {
                this.SegmentForPostbuild = this.GetProjectFromSdxrootPath(this.ProjectPath);
            }

            this.SourceRootRelativeMakeDirectory = this.GetSourceRootRelativeMakeDirectory();
        }

        /// <summary>
        /// Gets the project from sdxroot path.
        /// </summary>
        /// <param name="sdxrootPath">The sdxroot path.</param>
        /// <returns>The name of the project (depot)</returns>
        /// <exception cref="System.ArgumentException">Specified path is not a correct sub directory of sdxroot:  + sdxrootPath</exception>
        private string GetProjectFromSdxrootPath(string sdxrootPath)
        {
            if (string.IsNullOrWhiteSpace(sdxrootPath))
            {
                throw new ArgumentNullException("sdxrootPath");
            }

            string sdxroot = this.SourceRoot;
            if (string.IsNullOrWhiteSpace(sdxroot))
            {
                throw new InvalidOperationException("Could not access environment variable sdxroot");
            }

            // Replace to use as regex
            sdxroot = sdxroot.Replace(@"\", @"\\").Replace(".", @"\.");
            var match = Regex.Match(sdxrootPath.Trim(), string.Format(@"^{0}\\?([^\\]+)", sdxroot), RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                throw new InvalidOperationException(string.Format("Could not derive project name from path [{0}] because the path does not begin with the value [{1}] of sdxroot environment variable.", sdxrootPath, sdxroot));
            }

            return match.Groups[1].Value;
        }

        /// <summary>
        /// Gets the source root relative make directory.
        /// </summary>
        /// <returns>Make directory relative to the source root.</returns>
        /// <exception cref="System.ArgumentException">Make directory is not rooted in the source root.</exception>
        private string GetSourceRootRelativeMakeDirectory()
        {
            if (!this.MakeDirectory.StartsWith(this.SourceRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Make directory is not rooted in the source root.");
            }

            return this.MakeDirectory.Substring(this.SourceRoot.Length).TrimStart('\\');
        }

        /// <summary>
        /// Logs of in debug mode.
        /// </summary>
        /// <param name="formatString">The format string.</param>
        /// <param name="args">The arguments.</param>
        public void LogDebug(string formatString, params object[] args)
        {
            if (this.Debug)
            {
                Trace.TraceInformation(formatString, args);
            }
        }

        /// <summary>
        /// Logs the specified format string.
        /// </summary>
        /// <param name="formatString">The format string.</param>
        /// <param name="args">The arguments.</param>
        public void Log(string formatString, params object[] args)
        {
            Trace.TraceInformation(formatString, args);
        }

        /// <summary>
        /// Returns a <see cref="System.String" /> that represents this instance.
        /// </summary>
        /// <returns>
        /// A <see cref="System.String" /> that represents this instance.
        /// </returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "Object Root: [{0}]\n", this.ObjectRoot);
            sb.AppendFormat(CultureInfo.InvariantCulture, "Binary Root: [{0}]\n", this.BinaryRoot);
            sb.AppendFormat(CultureInfo.InvariantCulture, "Debug: [{0}]\n", this.Debug);
            sb.AppendFormat(CultureInfo.InvariantCulture, "Project Path: [{0}]\n", this.ProjectPath);
            sb.AppendFormat(CultureInfo.InvariantCulture, "Target Segment: [{0}]\n", this.TargetSegment);
            return sb.ToString();
        }

        /// <summary>
        /// Multis the languages specified.
        /// </summary>
        /// <returns>True if multi languages are specified</returns>
        public bool MultiLanguagesSpecified()
        {
            if (this.MultiLanguages.Contains("none"))
            {
                return false;
            }

            return this.MultiLanguages.Count > 0;
        }
    }
}
