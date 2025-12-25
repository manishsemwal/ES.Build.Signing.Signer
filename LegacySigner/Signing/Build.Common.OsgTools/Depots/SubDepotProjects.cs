// <copyright file="SubDepotProjects.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A class to provide methods for using
    /// information in tools\subdepot_projects.txt
    /// </summary>
    public class SubDepotProjects
    {
        /// <summary>
        /// A list of all subdepot project data found.
        /// </summary>
        private List<SubDepotProjectData> projects = new List<SubDepotProjectData>();

        /// <summary>
        /// Initializes a new instance of the <see cref="SubDepotProjects"/> class.
        /// </summary>
        /// <param name="projectFile">Full path to the sub depot project file.</param>
        public SubDepotProjects(string projectFile)
        {
            if (string.IsNullOrWhiteSpace(projectFile))
            {
                throw new ArgumentNullException(projectFile);
            }

            if (!LongFile.Exists(projectFile))
            {
                throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "Given subdepot project file {0} does not exist.", projectFile));
            }

            this.SubDepotProjectFilePath = projectFile;
            this.ParseSubDepotProjectFile();
        }

        /// <summary>
        /// Full path to the sub depot project file.
        /// </summary>
        public string SubDepotProjectFilePath { get; private set; }

        /// <summary>
        /// Determine if a given sub depot project
        /// full path is valid.
        /// </summary>
        /// <param name="fullPath">A subdepot project full path.</param>
        /// <returns>True if the given path is a valid sub depot path. False, otherwise. </returns>
        public bool IsValidSubdepotFullPath(string fullPath)
        {
            bool isValid = false;

            if (string.IsNullOrWhiteSpace(fullPath))
            {
                throw new ArgumentNullException("fullPath");
            }

            if (this.projects.FirstOrDefault(projectData => projectData.FullPath.Equals(fullPath, StringComparison.InvariantCultureIgnoreCase)) != null)
            {
                isValid = true;
            }

            return isValid;
        }

        /// <summary>
        /// Get the full SubDepotProjectData
        /// for a given sub depot name.
        /// </summary>
        /// <param name="projectName">Name of a project.</param>
        /// <returns>A SubDepotProjectData object.</returns>
        public SubDepotProjectData GetSubDepotProjectDataByProjectName(string projectName)
        {
            if (string.IsNullOrWhiteSpace(projectName))
            {
                throw new ArgumentNullException("projectName");
            }

            return this.projects.FirstOrDefault(projectData => projectData.ProjectName.Equals(projectName, StringComparison.InvariantCultureIgnoreCase));
        }

        /// <summary>
        /// Parse sub depot project file to store the project data
        /// </summary>
        private void ParseSubDepotProjectFile()
        {
            string[] subDepotProjectAllLines = LongFile.ReadAllLines(this.SubDepotProjectFilePath);

            string projectName = string.Empty;
            string depot = string.Empty;
            string path = string.Empty;
            string fullPath = string.Empty;
            string donorDepot = string.Empty;
            string description = string.Empty;
            bool exclude = false;
            bool startOfNewProject = false;
            int length = subDepotProjectAllLines.Length;

            for (int i = 0; i < length; i++)
            {
                string line = subDepotProjectAllLines[i].Trim();

                // Found new project section
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    // Before starting a new project data, create and store
                    // information of the last project data.
                    if (startOfNewProject)
                    {
                        SubDepotProjectData projectData = new SubDepotProjectData(projectName, depot, path, fullPath, donorDepot, description, exclude);
                        this.projects.Add(projectData);
                    }

                    startOfNewProject = true;
                    projectName = line.Replace("[", string.Empty).Replace("]", string.Empty).Trim();
                }
                else if (line.Contains("="))
                {
                    var parts = line.Split('=');
                    string name = parts[0].Trim();
                    string value = parts[1].Trim();

                    if (name.Equals("depot", StringComparison.InvariantCultureIgnoreCase))
                    {
                        depot = value;
                    }
                    else if (name.Equals("path", StringComparison.InvariantCultureIgnoreCase))
                    {
                        path = value;
                    }
                    else if (name.Equals("fullpath", StringComparison.InvariantCultureIgnoreCase))
                    {
                        fullPath = value;
                    }
                    else if (name.Equals("donordepot", StringComparison.InvariantCultureIgnoreCase))
                    {
                        donorDepot = value;
                    }
                    else if (name.Equals("donordepot", StringComparison.InvariantCultureIgnoreCase))
                    {
                        donorDepot = value;
                    }
                    else if (name.Equals("description", StringComparison.InvariantCultureIgnoreCase))
                    {
                        description = value;
                    }
                    else if (name.Equals("excludeonly", StringComparison.InvariantCultureIgnoreCase))
                    {
                        exclude = value.Equals("true") ? true : false;
                    }
                }

                // Add the last project when reaching the
                // last index as there will be
                // no more [projectname] after this
                if (i == length - 1)
                {
                    SubDepotProjectData projectData = new SubDepotProjectData(projectName, depot, path, fullPath, donorDepot, description, exclude);
                    this.projects.Add(projectData);
                }
            }
        }
    }
}
