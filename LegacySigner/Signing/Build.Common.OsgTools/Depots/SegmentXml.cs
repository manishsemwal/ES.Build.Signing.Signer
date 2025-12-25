//------------------------------------------------------------------------------
// <copyright file="SegmentXml.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// <owner current="true" primary="true">Choden Konigsmark (svenkon)</owner>
//------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    //using System.IO; Use long versions of Path, Directory, and File
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Xml.Linq;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Represents the information contained in %razzletoolpath%\segment.xml
    /// </summary>
    public class SegmentXml
    {
        /// <summary>
        /// The lazy instance
        /// </summary>
        private static readonly Lazy<SegmentXml> LazyInstance = new Lazy<SegmentXml>(() => new SegmentXml());

        /// <summary>
        /// Gets the instance.
        /// </summary>
        /// <value>
        /// The instance.
        /// </value>
        public static SegmentXml Instance { get { return LazyInstance.Value; } }

        /// <summary>
        /// A set of xbox segment containing manifests that
        /// were converted to be processed in build.
        /// </summary>
        public static HashSet<string> XboxManifestSegments = new HashSet<string> { "xbsystem", "xbhost" };

        /// <summary>
        /// Initializes a new instance of the <see cref="SegmentXml"/> class.
        /// </summary>
        /// <exception cref="System.ArgumentNullException">
        /// Could not read current major versiom from ntverp.
        /// or
        /// Could not read current minor versiom from ntverp.
        /// or
        /// Could not read current build number from build name.
        /// or
        /// Could not read current qfe version from build name.
        /// </exception>
        public SegmentXml()
        {
            this.SegmentToVersion = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            this.CurrentMajorVersion = this.ReadMajorVersionFromNtverp();
            if (string.IsNullOrWhiteSpace(this.CurrentMajorVersion))
            {
                throw new ArgumentNullException("CurrentMajorVersion", "Could not read current major versiom from ntverp.");
            }

            this.CurrentMinorVersion = this.ReadMinorVersionFromNtverp();
            if (string.IsNullOrWhiteSpace(this.CurrentMinorVersion))
            {
                throw new ArgumentNullException("Could not read current minor versiom from ntverp.");
            }

            this.CurrentBuildNumber = this.ReadBuildNumberFromBuildname();
            if (string.IsNullOrWhiteSpace(this.CurrentBuildNumber))
            {
                throw new ArgumentNullException("Could not read current build number from build name.");
            }

            this.CurrentQfeNumber = this.ReadBuildQfeNumberFromBuildname();
            if (string.IsNullOrWhiteSpace(this.CurrentQfeNumber))
            {
                throw new ArgumentNullException("Could not read current qfe version from build name.");
            }

            this.CurrentFullVersion = string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}", this.CurrentMajorVersion, this.CurrentMinorVersion, this.CurrentBuildNumber, this.CurrentQfeNumber);
            this.ParseSegmentXml();
        }

        /// <summary>
        /// Gets or sets the segment to version.
        /// </summary>
        /// <value>
        /// The segment to version.
        /// </value>
        private Dictionary<string, string> SegmentToVersion { get; set; }

        /// <summary>
        /// Parses the segment XML.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">Found a 'timebuildSegment' in 'segment.xml' that doesn't have a 'name' attribute.</exception>
        private void ParseSegmentXml()
        {
            string pathToSegmentXml = LongPath.Combine(Environment.GetEnvironmentVariable("sdxroot"), "tools", "segment.xml");
            XDocument segmentXml = XDocument.Load(pathToSegmentXml);
            foreach (var descendentNode in segmentXml.Descendants("timebuildSegment"))
            {
                if (descendentNode.Attribute("name") == null)
                {
                    // Skipping because the segment doesn't have a valid name.
                    throw new InvalidOperationException("Found a 'timebuildSegment' in 'segment.xml' that doesn't have a 'name' attribute.");
                }

                string segmentName = descendentNode.Attribute("name").Value;
                string majorVersion = this.CurrentMajorVersion;
                string minorVersion = this.CurrentMinorVersion;
                string buildNumber = this.CurrentBuildNumber;
                string qfeNumber = this.CurrentQfeNumber;

                var majorNode = descendentNode.Descendants("VersionMajor").FirstOrDefault();
                if (majorNode != null && !string.IsNullOrWhiteSpace(majorNode.Value))
                {
                    majorVersion = majorNode.Value;
                }

                var minorNode = descendentNode.Descendants("VersionMinor").FirstOrDefault();
                if (minorNode != null && !string.IsNullOrWhiteSpace(minorNode.Value))
                {
                    minorVersion = minorNode.Value;
                }

                var buildNumberNode = descendentNode.Descendants("VersionBuildNumber").FirstOrDefault();
                if (buildNumberNode != null && !string.IsNullOrWhiteSpace(buildNumberNode.Value))
                {
                    buildNumber = buildNumberNode.Value;
                }

                var revisionNode = descendentNode.Descendants("VersionRevision").FirstOrDefault();
                if (revisionNode != null && !string.IsNullOrWhiteSpace(revisionNode.Value))
                {
                    qfeNumber = revisionNode.Value;
                }

                string fullVersion = string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}", majorVersion, minorVersion, buildNumber, qfeNumber);
                this.SegmentToVersion.Add(segmentName, fullVersion);
            }
        }

        /// <summary>
        /// Gets the segment version.
        /// </summary>
        /// <param name="segment">The segment.</param>
        /// <returns>The version for the specified segment.</returns>
        public string GetSegmentVersion(string segment)
        {
            if (this.SegmentToVersion.ContainsKey(segment))
            {
                return this.SegmentToVersion[segment];
            }
            else
            {
                return this.CurrentFullVersion;
            }
        }

        /// <summary>
        /// Gets or sets the current major version.
        /// </summary>
        /// <value>
        /// The current major version.
        /// </value>
        public string CurrentMajorVersion { get; set; }

        /// <summary>
        /// Gets or sets the current minor version.
        /// </summary>
        /// <value>
        /// The current minor version.
        /// </value>
        public string CurrentMinorVersion { get; set; }

        /// <summary>
        /// Gets or sets the current build number.
        /// </summary>
        /// <value>
        /// The current build number.
        /// </value>
        public string CurrentBuildNumber { get; set; }

        /// <summary>
        /// Gets or sets the current qfe number.
        /// </summary>
        /// <value>
        /// The current qfe number.
        /// </value>
        public string CurrentQfeNumber { get; set; }

        /// <summary>
        /// Gets or sets the current full version.
        /// </summary>
        /// <value>
        /// The current full version.
        /// </value>
        public string CurrentFullVersion { get; set; }

        /// <summary>
        /// Regex matches the specified file.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="regularExpression">The regular expression.</param>
        /// <returns>Match string</returns>
        private string RegexMatchFile(string path, string regularExpression)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentNullException("path");
            }

            if (string.IsNullOrWhiteSpace(regularExpression))
            {
                throw new ArgumentNullException("regularExpression");
            }

            if (!LongFile.Exists(path))
            {
                throw new System.IO.FileNotFoundException(path);
            }

            // Create a list
            List<string> expressions = new List<string>();
            expressions.Add(regularExpression);
            IDictionary<string, string> results = RegexMatchFile(path, expressions);
            if (results.Count > 0)
            {
                return results[regularExpression];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Regex matches the specified file.
        /// </summary>
        /// <param name="filePath">The file path.</param>
        /// <param name="regularExpressions">The regular expressions.</param>
        /// <returns>Match strings</returns>
        /// <exception cref="System.ArgumentNullException">filePath or regularExpressions is null.</exception>
        /// <exception cref="System.IO.FileNotFoundException">filePath:  + filePath</exception>
        /// <exception cref="System.ArgumentException">regularExpressions must contain at least one element.</exception>
        public static IDictionary<string, string> RegexMatchFile(string filePath, IList<string> regularExpressions)
        {
            if (string.IsNullOrWhiteSpace(filePath) || regularExpressions == null)
            {
                throw new ArgumentNullException("filePath or regularExpressions is null.");
            }

            if (!LongFile.Exists(filePath))
            {
                throw new System.IO.FileNotFoundException("filePath: " + filePath);
            }

            if (regularExpressions.Count == 0)
            {
                throw new ArgumentException("regularExpressions must contain at least one element.");
            }

            // Create the actual Regex objects
            List<Regex> regexes = new List<Regex>();
            foreach (var r in regularExpressions)
            {
                regexes.Add(new Regex(r));
            }

            // Load the entire file into an array of lines, and then iterate them to find the match.
            // Not that this implies that huge files shouldn't be read this way.
            string[] lines = LongFile.ReadAllLines(filePath);

            // LINQ query to create a dictionary of regex matches
            Dictionary<string, string> results = regexes.ToDictionary<Regex, string, string>(
                regex => regex.ToString(),
                regex => lines.Select(line => regex.Match(line)).Where(match => match.Success).Select(match => match.Groups[1].Value).Single());

            return results;
        }

        /// <summary>
        /// Reads the major version from ntverp.
        /// </summary>
        /// <returns>Major version</returns>
        private string ReadMajorVersionFromNtverp()
        {
            string ntverpPath = Environment.ExpandEnvironmentVariables(Settings.Default.NtVerpPath);

            // Get the major and minor product version from ntverp.h
            string majorVersionRegex = @"#define\s+VER_PRODUCTMAJORVERSION\s+(\d+)\s*$";

            // Find match
            string majorVersion = this.RegexMatchFile(ntverpPath, majorVersionRegex);

            return majorVersion;
        }

        /// <summary>
        /// Reads the minor version from ntverp.
        /// </summary>
        /// <returns>Minor version</returns>
        private string ReadMinorVersionFromNtverp()
        {
            string ntverpPath = Environment.ExpandEnvironmentVariables(Settings.Default.NtVerpPath);

            // Get the major and minor product version from ntverp.h
            string minorVersionRegex = @"#define\s+VER_PRODUCTMINORVERSION\s+(\d+)\s*$";

            // Find match
            string minorVersion = this.RegexMatchFile(ntverpPath, minorVersionRegex);

            return minorVersion;
        }

        /// <summary>
        /// Reads the build number from buildname.
        /// </summary>
        /// <returns>Build number</returns>
        public string ReadBuildNumberFromBuildname()
        {
            string buildnamePath = Environment.ExpandEnvironmentVariables(Settings.Default.BuildNamePath);

            // Format of buildname.txt: build_number.qfe_number.[other_stuff]
            string buildNumberRegex = @"^(\d+).\d+.\S+";

            string buildNumber = this.RegexMatchFile(buildnamePath, buildNumberRegex);

            return buildNumber;
        }

        /// <summary>
        /// Reads the build qfe number from buildname.
        /// </summary>
        /// <returns>Qfe number</returns>
        public string ReadBuildQfeNumberFromBuildname()
        {
            string buildnamePath = Environment.ExpandEnvironmentVariables(Settings.Default.BuildNamePath);

            // Format of buildname.txt: build_number.qfe_number.[other_stuff]
            string buildQfeNumberRegex = @"^\d+.(\d+).\S+";

            string buildQfeNumber = this.RegexMatchFile(buildnamePath, buildQfeNumberRegex);

            return buildQfeNumber;
        }

        /// <summary>
        /// Verify if a given segment name is a valid segment in segment.xml
        /// </summary>
        /// <param name="segmentName">A segment name.</param>
        /// <returns>True if the segment name is a valid segment. False, otherwise.</returns>
        /// <remarks>Real dev depot name will return false.</remarks>
        public bool IsValidSegment(string segmentName)
        {
            bool validSegment = false;
            if (string.IsNullOrWhiteSpace(segmentName))
            {
                return validSegment;
            }
            else if (this.SegmentToVersion.ContainsKey(segmentName.ToLower()))
            {
                validSegment = true;
            }

            return validSegment;
        }
    }
}
