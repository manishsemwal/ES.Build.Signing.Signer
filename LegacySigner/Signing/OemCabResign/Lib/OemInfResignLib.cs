// ---------------------------------------------------------------------------
// <copyright file="oeminfresignlib.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemInfResign
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Build.Utilities;
    using Microsoft.Internal.Windows.Tools.Signing.OemResign;

    /// <summary>
    /// Resigns a set of infs by policy
    /// </summary>
    public class OemInfResignLib
    {
        public class ResignData
        {
            public string SourceFolder { get; private set; }

            public string DestinationFolder { get; private set; }

            public ResignData(string sourceFolder, string destinationFolder)
            {
                if (string.IsNullOrEmpty(sourceFolder))
                {
                    throw new ArgumentException("can not be null or empty", nameof(sourceFolder));
                }
                if (string.IsNullOrEmpty(destinationFolder))
                {
                    throw new ArgumentException("can not be null or empty", nameof(destinationFolder));
                }

                SourceFolder = sourceFolder;
                DestinationFolder = destinationFolder;
            }
        }

        private List<string> InfFolderListToProcess { get; set; }

        private List<ResignData> SignList { get; set; }

        public string HashUtilPath { get; set; }

        public string Inf2CatPath { get; set; }

        private string OemScenario { get; set; }

        public string SignerPath { get; set; }

        public string Urtrun64Path { get; set; }

        public string InfTargetArch { get; set; }

        private List<string> FileExceptionsList { get; set; }

        private static readonly string[] signableExtensions = { "dll", "exe", "sys" };

        private static readonly string[] skipCopyExtensions = { "signinfo" };

        /// <summary>
        ///
        /// </summary>
        /// <param name="infFolderPath">Path to folder containing all infs to signerWrapper</param>
        /// <param name="destinationPath">Destination path for signed infs</param>
        /// <param name="oemScenario">Oem scenario name to signerWrapper under</param>
        /// <param name="fileExceptionsList">List containing file to be excluded from signing</param>
        public OemInfResignLib(string infFolderPath, string destinationPath, string oemScenario, IEnumerable<string> fileExceptionsList)
        {
            if (infFolderPath == null)
            {
                throw new ArgumentNullException(nameof(infFolderPath));
            } else if (destinationPath.Contains(infFolderPath))
            {
                throw new ArgumentOutOfRangeException(nameof(destinationPath), string.Format(CultureInfo.InvariantCulture, "Destination folder can not be under Source folder path"));
            }

            InfFolderListToProcess = new List<string>();
            if (LongDirectory.Exists(infFolderPath))
            {
                // Seek for Infs recursively
                SeekInfs(infFolderPath);
            }
            else
            {
                throw new System.IO.DirectoryNotFoundException(string.Format(CultureInfo.InvariantCulture, "Unable to find or access the folder: {0}", infFolderPath));
            }

            if (InfFolderListToProcess.Count == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(infFolderPath), string.Format(CultureInfo.InvariantCulture, "{0} must have at least contain one folder with Inf packages", nameof(infFolderPath)));
            }

            // Make them distinct in case
            InfFolderListToProcess = InfFolderListToProcess.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var nonExistantFolders = InfFolderListToProcess.Where(folder => !LongDirectory.Exists(folder)).ToList();
            if (nonExistantFolders.Any())
            {
                throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "Unable to find or access the following files:" + string.Join(";", nonExistantFolders)));
            }

            OemScenario = oemScenario;

            if (!LongDirectory.Exists(destinationPath))
            {
                LongDirectory.CreateDirectory(destinationPath);
            }

            //Build the file exception list
            FileExceptionsList = new List<string>();
            if (fileExceptionsList != null)
            {
                foreach (var fileException in fileExceptionsList)
                {
                    //Use relative path and filename
                    fileException.Replace(infFolderPath, "").TrimStart('\\');
                    if (!string.IsNullOrWhiteSpace(fileException))
                    {
                        FileExceptionsList.Add(fileException);
                    }
                }
            }

            SignList = new List<ResignData>();
            foreach (var inputInfFolder in InfFolderListToProcess)
            {
                // Get the current folder path relative to the root folder path
                string folder = inputInfFolder.Replace(infFolderPath, "").TrimStart('\\');

                var dest = LongPath.Combine(destinationPath, folder);
                SignList.Add(new ResignData(inputInfFolder, dest));
            }
        }

        public void Resign()
        {
            var hashUtil = new HashUtilWrapper(HashUtilPath);
            var resign = new SignerWrapper(SignerPath);
            var inf2cat = new Inf2CatWrapper(Urtrun64Path, Inf2CatPath, InfTargetArch );

            Parallel.ForEach(SignList, t => ResignItem(t, OemScenario, hashUtil, resign, inf2cat));
        }

        public void ResignItem(ResignData resignData, string oemScenario, HashUtilWrapper hashUtil, SignerWrapper signerWrapper, Inf2CatWrapper inf2Cat)
        {
            var resignPolicy = new ResignPolicy(oemScenario);

            // Make a working folder under temp
            var workingFolder = LongPath.Combine(Environment.GetEnvironmentVariable("TEMP"), Guid.NewGuid().ToString());

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Resigning '{0}' to '{1}', via '{2}'", resignData.SourceFolder, resignData.DestinationFolder, workingFolder));

            // Copy the inf folder to working folder
            DirectoryCopy(resignData.SourceFolder, workingFolder);

            // Get the list of files that need to be resigned
            var infFolderFiles = LongDirectory.GetFiles(workingFolder);
            foreach (string file in infFolderFiles)
            {
                var ext = LongPath.GetExtension(file).Trim('.').ToLower();
                if (signableExtensions.Contains(ext))
                {
                    bool skipfile = false;
                    // Check if the file is in the exception list
                    foreach (var fileException in FileExceptionsList)
                    {
                        if (file.EndsWith(fileException, StringComparison.InvariantCultureIgnoreCase))
                        {
                            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Found '{0}' in the exception list. Skipping signing", fileException));
                            skipfile = true;
                        }
                    }
                    if (!skipfile)
                    {
                        // Get the scenario for eachf ile
                        resignPolicy.StageResignFile(file, hashUtil);
                    }
                }
            }

            // Resign files
            resignPolicy.ResignStagedFiles(signerWrapper);

            // Find all catalog files
            var catalogFiles = LongDirectory.GetFiles(workingFolder, "*.cat");

            // If file is read-only, reset its attributes
            foreach (var catalogFile in catalogFiles)
            {
                var attributes = LongFile.GetAttributes(catalogFile);
                if ((attributes & System.IO.FileAttributes.ReadOnly) == System.IO.FileAttributes.ReadOnly)
                {
                    LongFile.SetAttributes(catalogFile, attributes & ~System.IO.FileAttributes.ReadOnly);
                }
            }

            if (resignPolicy.FilesResigned)
            {
                // Rebuild catalogs in the folder
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Regenerating catalogs in '{0}'", workingFolder));
                inf2Cat.Inf2Cat(workingFolder);
            }

            // Resing all catalog files
            foreach (var catalogFile in catalogFiles)
            {
                // Sign the catalog file using the Windows System Component Verification
                signerWrapper.SignFile(catalogFile, "WindowsSystemComponent");
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Resigned catalog file:'{0}'", catalogFile));
            }

            // Publish working directory to the output folder
            DirectoryCopy(workingFolder, resignData.DestinationFolder);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Resigned '{0}' to '{1}'", resignData.SourceFolder, resignData.DestinationFolder));
        }

        /// <summary>
        /// Utility method that traverses a directory tree seeking folders that contain Inf files
        /// </summary>
        /// <param name="targetDirectory">The root of the directory tree to traverse</param>
        private void SeekInfs(string targetDirectory)
        {
            // Check if the directory contains Inf files.
            string[] infFilesInFolder = LongDirectory.GetFiles(targetDirectory, "*.inf");
            if (infFilesInFolder.Length > 0)
            {
                InfFolderListToProcess.Add(targetDirectory);
            }

            // Recurse into subdirectories of this directory.
            string[] subdirectoryEntries = LongDirectory.GetDirectories(targetDirectory);
            foreach (string subdirectory in subdirectoryEntries)
                SeekInfs(subdirectory);

        }

        /// <summary>
        /// Utility method that copies a source folder tree into the destination
        /// </summary>
        /// <param name="sourceDirectory">The root path of the directory to be copied</param>
        /// <param name="targetDirectory">The path of the target directory</param>
        private void DirectoryCopy(string sourceDirectory, string targetDirectory)
        {
            LongDirectoryInfo dir = new LongDirectoryInfo(sourceDirectory);
            if (!dir.Exists)
            {
                throw new System.IO.DirectoryNotFoundException(
                    "Source directory does not exist or could not be found: "
                    + sourceDirectory);
            }

            // If the destination directory doesn't exist, create it.
            if (!LongDirectory.Exists(targetDirectory))
            {
                LongDirectory.CreateDirectory(targetDirectory);
            }

            // Get the files in the directory and copy them to the new location.
            LongFileInfo[] files = dir.GetFiles();
            foreach (LongFileInfo file in files)
            {
                var ext=file.Extension.Trim('.').ToLower();
                if (!skipCopyExtensions.Contains(ext))
                {
                    string temppath = LongPath.Combine(targetDirectory, file.Name);
                    file.CopyTo(temppath, true);
                }
            }

            // Recurse into subdirectories of this directory.
            LongDirectoryInfo[] subdirectoryEntries = dir.GetDirectories();
            foreach (LongDirectoryInfo subdir in subdirectoryEntries)
            {
                string temppath = LongPath.Combine(targetDirectory, subdir.Name);
                DirectoryCopy(subdir.FullName, temppath);

            }
        }
    }
}