// <copyright file="CommonPathHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// This class contains common methods to deal with paths.
    /// </summary>
    public static class CommonPathHelper
    {
        /// <summary>
        /// Gets or sets the name of the machine.
        /// </summary>
        /// <value>
        /// The name of the machine.
        /// </value>
        public static string MachineName { get; set; }

        /// <summary>
        /// Initializes the <see cref="CommonPathHelper"/> class.
        /// </summary>
        static CommonPathHelper()
        {
            CommonPathHelper.MachineName = Environment.GetEnvironmentVariable("COMPUTERNAME") ?? string.Empty;
        }

        /// <summary>
        /// Generates a unique temporary file path, makes sure that the directory exists, but does not create the file.
        /// </summary>
        /// <returns>Path to a temp file</returns>
        public static string GenerateUniqueTempFilePath() {
            string directory = LongPath.GetTempPath();
            string fileName = LongPath.GetRandomFileName();
            string machineSpecificDirectoryPath = LongPath.Combine(directory, CommonPathHelper.MachineName);
            LongDirectory.CreateDirectory(machineSpecificDirectoryPath);
            string fullPath = LongPath.Combine(machineSpecificDirectoryPath, fileName);
            return fullPath;
        }
    }
}
