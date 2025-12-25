// ---------------------------------------------------------------------------
// <copyright file="BuildData.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Build
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Xml.Linq;
    using Utilities;
    using static System.FormattableString;

    /// <summary>
    /// Class used to retrieve information about the current build
    /// </summary>
    public static class BuildData
    {
        #region Environment Variables/Paths
        /// <summary>
        /// Root directory for holding metadata about a build using TimeBuild
        /// </summary>
        public const string TimeBuildDirVar = "TimeBuild_STATE_DIR";

        /// <summary>
        /// Environment variable in Razzle that points to the root of a binaries tree
        /// </summary>
        public const string NtTreeVar = "_NTTREE";

        /// <summary>
        /// Constantly changing temporary file area during TimeBuild
        /// </summary>
        public const string TempVar = "TEMP";

        /// <summary>
        /// TimeBuild changes the TEMP directory, TMP holds original TEMP set in Razzle
        /// </summary>
        public const string TmpVar = "TMP";

        /// <summary>
        /// Defined when a build is segmented, defines what project the build is working on
        /// </summary>
        public const string ProjectVar = "PROJECT";

        /// <summary>
        /// If a build is segmented, _NTTREE_BAK is the original location of _NTTREE
        /// </summary>
        public const string NtTreeBakVar = "_NTTREE_BAK";

        /// <summary>
        /// File that holds basic information related to the build notification service
        /// </summary>
        public const string BnsPath = @"Bns.xml";

        /// <summary>
        /// Contains build information
        /// </summary>
        public const string NotificationPath = @"Notification.xml";

        /// <summary>
        /// Contains build information, referenced in original script but unsure if it is still used
        /// </summary>
        public const string BuildNotifyPath = @"build-notify.xml";

        /// <summary>
        /// Contains all the information from Bns.xml plus extra information about the current task
        /// </summary>
        public const string TaskNotifyPath = @"task-notify.xml";

        /// <summary>
        /// Directory that holds different logs about the build
        /// </summary>
        public const string BuildLogsPath = @"build_logs";
        #endregion

        /// <summary>
        /// Find the MasterBuildGuid, it can be located in multiple paths depending on what stage the build is at. Check all the paths
        /// and possible files it could live in and then extract the BuildGuid
        /// </summary>
        /// <returns>The MasterBuildGuid if it can find it, otherwise will throw error</returns>
        public static Guid GetMasterBuildGuid()
        {
            string timeBuildDir = Environment.GetEnvironmentVariable(TimeBuildDirVar);
            string ntTreeDir = Environment.GetEnvironmentVariable(NtTreeVar);
            string tempDir = Environment.GetEnvironmentVariable(TempVar);
            string tmpDir = Environment.GetEnvironmentVariable(TmpVar);
            List<string> filePaths = new List<string>();
            if (!string.IsNullOrEmpty(timeBuildDir))
            {
                filePaths.Add(Path.Combine(timeBuildDir, TaskNotifyPath));
                filePaths.Add(Path.Combine(timeBuildDir, BnsPath));
            }

            if (!string.IsNullOrEmpty(ntTreeDir))
            {
                filePaths.Add(Path.Combine(ntTreeDir, BuildLogsPath, BuildNotifyPath));
                filePaths.Add(Path.Combine(ntTreeDir, BuildLogsPath, NotificationPath));
            }

            if (!string.IsNullOrEmpty(tempDir))
            {
                filePaths.Add(Path.Combine(tempDir, BnsPath));
            }

            if (!string.IsNullOrEmpty(tmpDir))
            {
                filePaths.Add(Path.Combine(tmpDir, BnsPath));
            }

            foreach (string path in filePaths)
            {
                if (LongFile.Exists(path))
                {
                    string guid;
                    using (var stream = LongFile.OpenText(path))
                    {
                        XElement timebuildElement = XDocument.Load(stream).Element("Timebuild");
                        if (timebuildElement == null)
                        {
                            throw new InvalidOperationException(Invariant($"XML Path could not be traversed, missing Timebuild element in {path}."));
                        }
                        XElement headerElement = timebuildElement.Element("Header");
                        if (headerElement == null)
                        {
                            throw new InvalidOperationException(Invariant($"XML Path could not be traversed, missing Header element in {path}."));
                        }
                        XAttribute buildGuidAttribute = headerElement.Attribute("BuildGuid");
                        if (buildGuidAttribute == null)
                        {
                            throw new InvalidOperationException(Invariant($"XML Path could not be traversed, missing BuildGuid attribute in {path}."));
                        }
                        guid = buildGuidAttribute.Value;
                    }
                    return new Guid(guid);
                }
            }
            throw new InvalidOperationException("Build guid could not be found, no expected files existed.");
        }
    }
}