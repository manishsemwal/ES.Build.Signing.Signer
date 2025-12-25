// ---------------------------------------------------------------------------
// <copyright file="oemcabresignlib.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemCabResign
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Build.Utilities;
    using Microsoft.Internal.Windows.Tools.Signing.OemResign;

    /// <summary>
    /// Resigns a set of cabs by policy
    /// </summary>
    public class OemCabResignLib
    {
        public class ResignData
        {
            public string SourceFile { get; private set; }

            public string DestinationFile { get; private set; }

            public ResignData(string sourceFile, string destinationFile)
            {
                if (string.IsNullOrEmpty(sourceFile))
                {
                    throw new ArgumentException("can not be null or empty", nameof(sourceFile));
                }
                if (string.IsNullOrEmpty(destinationFile))
                {
                    throw new ArgumentException("can not be null or empty", nameof(destinationFile));
                }

                SourceFile = sourceFile;
                DestinationFile = destinationFile;
            }
        }

        private List<ResignData> SignList { get; set;  }

        public string HashUtilPath { get; set; }

        public string MakeCatPath { get; set; }

        private string OemScenario { get; set;  }

        public string PkgSignToolPath { get; set; }

        public string SignerPath { get; set;  }

        public string UrtrunPath { get; set;  }

        private static readonly string[] UnsignableExtensions = { "cer", "der", "p7b", "p7" };

        /// <summary>
        ///
        /// </summary>
        /// <param name="cabList">List file containing all cabs to signerWrapper</param>
        /// <param name="destination">Destination path for signed cabs</param>
        /// <param name="oemScenario">Oem scenario name to signerWrapper under</param>
        public OemCabResignLib(IEnumerable<string> cabList, string destination, string oemScenario)
        {
            if (cabList == null)
            {
                throw new ArgumentNullException(nameof(cabList));
            }
            var cabsToSign = new List<string>();
            foreach (var cab in cabList)
            {
                if (cab.Contains("*"))
                {
                    cabsToSign.AddRange(LongDirectory.GetFiles(cab));
                }
                else
                {
                    cabsToSign.Add(cab);
                }
            }

            if (cabsToSign.Count == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cabList), string.Format(CultureInfo.InvariantCulture, "{0} must have at least one item", nameof(cabList)));
            }

            // Make them distinct in case
            cabsToSign = cabsToSign.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var nonExistantFiles = cabsToSign.Where(file => !LongFile.Exists(file)).ToList();
            if (nonExistantFiles.Any())
            {
                throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "Unable to find or access the following files:" + string.Join(";", nonExistantFiles)));
            }

            if (!LongDirectory.Exists(destination))
            {
                LongDirectory.CreateDirectory(destination);
            }

            SignList = new List<ResignData>();
            foreach (var inputCab in cabsToSign)
            {
                var dest = LongPath.Combine(destination, LongPath.ChangeExtension(LongPath.GetFileName(inputCab), "cab"));
                SignList.Add(new ResignData(inputCab, dest));
            }
            OemScenario = oemScenario;
        }

        public void Resign()
        {
            var hashUtil = new HashUtilWrapper(HashUtilPath);
            var resign = new SignerWrapper(SignerPath);
            var makecat = new MakeCatWrapper(MakeCatPath);
            var packagesign = new PackageSignToolWrapper(UrtrunPath, PkgSignToolPath);

            Parallel.ForEach(SignList, t => ResignItem(t, OemScenario, hashUtil, resign, makecat, packagesign));
        }

        public void ResignItem(ResignData resignData, string oemScenario, HashUtilWrapper hashUtil, SignerWrapper signerWrapper, MakeCatWrapper makeCat, PackageSignToolWrapper packagesign)
        {
            var resignPolicy = new ResignPolicy(oemScenario);

            // Make a working folder under temp
            var workingFolder = LongPath.Combine(Environment.GetEnvironmentVariable("TEMP"), Guid.NewGuid().ToString());

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Resigning '{0}' to '{1}' via '{2}'", resignData.SourceFile, resignData.DestinationFile, workingFolder));

            // Crack the cab to working folder
            packagesign.Unpack(resignData.SourceFile, workingFolder);

            // Get the list of files that need to be resigned
            var lines = LongFile.ReadAllLines(LongPath.Combine(workingFolder, "embedded_sign.csv"));

            // Get the scenario for each file
            foreach (var file in lines)
            {
                var ext = LongPath.GetExtension(file).Trim('.').ToLower();
                if (UnsignableExtensions.Contains(ext))
                {
                    continue;
                }
                resignPolicy.StageResignFile(file, hashUtil);
            }

            // Resign files
            resignPolicy.ResignStagedFiles(signerWrapper);

            // Update the manifest for the package
            packagesign.Update(workingFolder);

            // Rebuild catalog
            makeCat.MakeCat(LongPath.Combine(workingFolder, "content.cdf"));

            // signerWrapper catalog
            signerWrapper.SignFile(LongPath.Combine(workingFolder, "update.cat"), "WindowsSystemComponent");

            // Rebuild cab
            packagesign.Pack(workingFolder, resignData.DestinationFile);

            // Sign the cab using the scenario that matches to COPS id 401 from signpkgs.cmd
            signerWrapper.SignFile(resignData.DestinationFile, "MicrosoftCorporation");

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Resigned '{0}' to '{1}'", resignData.SourceFile, resignData.DestinationFile));
        }
    }
}