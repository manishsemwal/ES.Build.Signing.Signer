// <copyright file="SegmentedDepots.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System;
    using System.Collections.Generic;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Text.RegularExpressions;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Provides methods to get the servicing stack depots, needed to install the servicing stack onto the foundation.
    /// Based on tools\SegmentedDepots.pm
    /// </summary>
    public class SegmentedDepots
    {
        /// <summary>
        /// Determines whether the specified depot is a valid development depot.
        /// </summary>
        /// <param name="depot">The depot.</param>
        /// <returns>true or false</returns>
        public static bool IsValidDevDepot(string depot)
        {
            if (String.IsNullOrWhiteSpace(depot))
            {
                return false;
            }

            depot.Trim();

            if (String.Compare(depot, "mergedcomponents", true) == 0 || String.Compare(depot, "root", true) == 0)
            {
                return true;
            }

            return NTDepots.DevDepots.Count(devDepot => String.Compare(devDepot, depot, true) == 0) > 0;
        }

        /// <summary>
        /// Gets the servicing stack depots.
        /// </summary>
        /// <param name="pathToDeploymentsFile">The path to deployments file.</param>
        /// <param name="architecture">The architecture.</param>
        /// <returns>A list of servicing stack depots</returns>
        /// <exception cref="System.ArgumentNullException">pathToDeploymentsFile not correctly specified</exception>
        /// <exception cref="System.ArgumentException">File pathToDeploymentsFile does not exist</exception>
        /// <exception cref="System.IO.InvalidDataException">The deployment file does not have the expected format</exception>
        public static IList<DepotComponentData> GetServicingStackDepots(string pathToDeploymentsFile, string architecture)
        {
            if (String.IsNullOrWhiteSpace(pathToDeploymentsFile))
            {
                throw new ArgumentNullException("pathToDeploymentsFile not correctly specified");
            }

            if (!LongFile.Exists(pathToDeploymentsFile))
            {
                throw new ArgumentException("File pathToDeploymentsFile does not exist: " + pathToDeploymentsFile);
            }

            var depots = new List<DepotComponentData>();

            // Read file
            // Not interested in empty lines or lines that are comments
            var lines = LongFile.ReadAllLines(pathToDeploymentsFile)
                .Select(line => line.Trim())
                .Where(line => !String.IsNullOrWhiteSpace(line) && !line.StartsWith(";"));

            foreach (String line in lines)
            {
                if (!line.Contains("::"))
                {
                    throw new System.IO.InvalidDataException(String.Format("Encountered an incorrectly formatted line in file {0}.\nA double colon (::) is expected in line \n[$line] \nto seperate the deployment name from the component name and other data.", pathToDeploymentsFile));
                }

                // Split the line into chunks separated by ::
                // It is not specified whether one of the chunks can be empty
                var componentData = Regex.Split(line, "::");
                if (componentData.Length != 4 && componentData.Length != 5)
                {
                    throw new System.IO.InvalidDataException(String.Format("Malformed line detected. There must be either 4 or 5 chunks separated by '::'. File: {0}", pathToDeploymentsFile));
                }

                string depot = componentData[0];
                if (String.Compare(depot, "root", true) == 0)
                {
                    depot = "mergedcomponents";
                }

                // Check whether the depot is valid
                if (SegmentedDepots.IsValidDevDepot(depot))
                {
                    // If component has architecture specified and target architecture is given, they have to be equal
                    if(componentData.Length == 4 || String.IsNullOrWhiteSpace(architecture) || String.Compare(architecture, componentData[4], true) == 0)
                    {
                        depots.Add(new DepotComponentData(depot, componentData[1], componentData[2], componentData[3]));
                    }
                }
            }

            return depots;
        }

        /// <summary>
        /// Gets the servicing stack depots.
        /// </summary>
        /// <returns>A list of servicing stack depots</returns>
        public static IList<DepotComponentData> GetServicingStackDepots()
        {
            string path = LongPath.Combine(Environment.GetEnvironmentVariable("RazzleToolPath"), @"PostBuildScripts\servicingstack_deployments.txt");
            return SegmentedDepots.GetServicingStackDepots(path, "");
        }
    }
}
