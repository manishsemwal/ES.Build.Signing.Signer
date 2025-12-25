// <copyright file="SubDepotProjectData.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System;

    /// <summary>
    /// A class to represent data describing a sub depot project.
    /// </summary>
    public class SubDepotProjectData
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SubDepotProjectData"/> class.
        /// </summary>
        /// <param name="projectName">Name of the project.</param>
        /// <param name="depot">Name of the real depot.</param>
        /// <param name="path">Path of the project.</param>
        /// <param name="fullPath">Full path to the project.</param>
        /// <param name="donorDepot">Name of donor depot.</param>
        /// <param name="description">Description of the project.</param>
        /// <param name="excludeOnly">Exclude only attribute of the project.</param>
        public SubDepotProjectData(string projectName, string depot, string path, string fullPath, string donorDepot, string description, bool excludeOnly=false)
        {
            if (string.IsNullOrWhiteSpace(projectName))
            {
                throw new ArgumentNullException("projectName");
            }

            if (string.IsNullOrWhiteSpace(depot))
            {
                throw new ArgumentNullException("depot");
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentNullException("path");
            }

            this.ProjectName = projectName;
            this.Depot = depot;
            this.Path = path;
            this.FullPath = string.IsNullOrWhiteSpace(fullPath) ? string.Empty : fullPath;
            this.DonorDepot = string.IsNullOrWhiteSpace(donorDepot) ? string.Empty : donorDepot;
            this.Description = string.IsNullOrWhiteSpace(description) ? string.Empty : description;
            this.ExecludeOnly = excludeOnly;
        }


        /// <summary>
        /// Gets or sets the name of the project.
        /// </summary>
        public string ProjectName { get; private set; }

        /// <summary>
        /// Gets or sets the name of the current depot.
        /// </summary>
        public string Depot { get; private set; }

        /// <summary>
        /// Gets or sets the name of path to the project.
        /// </summary>
        public string Path { get; private set; }

        /// <summary>
        /// Gets or sets the name of the full path to the project.
        /// </summary>
        public string FullPath { get; private set; }

        /// <summary>
        /// Gets or sets the name of the donor depot.
        /// </summary>
        public string DonorDepot { get; private set; }

        /// <summary>
        /// Gets or sets the description of the project.
        /// </summary>
        public string Description { get; private set; }

        /// <summary>
        /// Gets or sets the exclude flag
        /// </summary>
        /// <remarks>
        /// Can only be used to exclude pieces from an existing enlistment.
        /// </remarks>
        public bool ExecludeOnly { get; private set; }
    }
}
