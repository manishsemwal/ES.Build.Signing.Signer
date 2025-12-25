// ----------------------------------------------------------------------------------------
// <copyright file="RazzleUtilities.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Razzle related utility methods.
    /// </summary>
    public static class RazzleUtilities
    {
        /// <summary>
        /// Generates the _NTTREE file paths.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <param name="targetDestination">The target destination string.</param>
        /// <returns>An enumerable of _NTTREE file paths.</returns>
        public static IEnumerable<string> GenerateNtTreeFilePaths(string file, string targetDestination)
        {
            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("File is null or whitespace.", "file");
            }

            if (string.IsNullOrWhiteSpace(targetDestination))
            {
                throw new ArgumentException("Target destination is null or whitespace, file is not binplaced to _NTTREE.", "targetDestination");
            }

            string ntTree = Environment.GetEnvironmentVariable("_NTTREE");
            if (string.IsNullOrWhiteSpace(ntTree))
            {
                throw new InvalidOperationException("_NTTREE is not set. Please check if running in a Razzle environment.");
            }

            return targetDestination.Split(new[] { ':' }).Select(destination => LongPath.Combine(ntTree, ResolveTargetDestinationSpecialCases(destination).TrimStart('\\'), file));
        }

        /// <summary>
        /// Generates the nttree target destinations.
        /// These are just names of the directories and not absolute paths.
        /// Removes '\' at the beginning of a target destination
        /// </summary>
        /// <param name="targetDestinationString">The target destination string.</param>
        /// <returns>An enumerable of resolved target destination strings</returns>
        public static IEnumerable<string> GenerateNtTreeTargetDestinations(string targetDestinationString)
        {
            string[] destinations = string.IsNullOrWhiteSpace(targetDestinationString) ? new string[0] : targetDestinationString.Split(new[] { ':' }).Select(str => str.Trim()).Select(str => str.TrimStart('\\')).ToArray();
            return destinations.Select(destination => ResolveTargetDestinationSpecialCases(destination));
        }

        /// <summary>
        /// Resolves the target destination based off the special cases noted on https://osgwiki.com/wiki/Main_Page.
        /// </summary>
        /// <param name="targetDestination">The target destination.</param>
        /// <returns>The resolved target destination.</returns>
        private static string ResolveTargetDestinationSpecialCases(string targetDestination)
        {
            string location = string.Empty;
            string architecture = Environment.GetEnvironmentVariable("build.arch");
            if (string.IsNullOrWhiteSpace(architecture))
            {
                throw new InvalidOperationException("build.arch is not set. Please check if running in a Razzle environment.");
            }

            if (!string.IsNullOrWhiteSpace(targetDestination))
            {
                switch (targetDestination.ToLowerInvariant())
                {
                    case "retail":
                    case "windows":
                        location = string.Empty;
                        break;
                    case "drivers":
                        location = "system32\\drivers";
                        break;
                    case "drvetc":
                        location = "system32\\drivers\\etc";
                        break;
                    case "config":
                        location = "system32\\config";
                        break;
                    case "system":
                        location = "system32";
                        break;
                    case "system16":
                        location = "system";
                        break;
                    case "printer":
                        location = "system32\\spool\\drivers\\w32" + architecture;
                        break;
                    case "prtprocs":
                        location = "system32\\spool\\prtprocs\\w32" + architecture;
                        break;
                    case "hal":
                        location = architecture.Equals("x86", StringComparison.OrdinalIgnoreCase) ? "system32" : string.Empty;
                        break;
                    default:
                        location = targetDestination;
                        break;
                }
            }

            return location;
        }
    }
}
