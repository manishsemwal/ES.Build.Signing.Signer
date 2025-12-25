// <copyright file="OemInfResignLib.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Util Urtrun

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Resigns a set of infs by policy.
/// </summary>
public class OemInfResignLib
{
    private List<string> InfFolderListToProcess { get; set; }

    private List<ResignData> SignList { get; set; }

    /// <summary>
    /// Gets or sets path to hashutil tool.
    /// </summary>
    public string? HashUtilPath { get; set; }

    /// <summary>
    /// Gets or sets path to Inf2Cat tool.
    /// </summary>
    public string? Inf2CatPath { get; set; }

    private string? OemScenario { get; set; }

    /// <summary>
    /// Gets or sets path to urtrun64.cmd.
    /// </summary>
    public string? Urtrun64Path { get; set; }

    /// <summary>
    /// Gets or sets target architecture for signed inf packages.
    /// </summary>
    public string InfTargetArch { get; set; }

    private List<string> FileExceptionsList { get; set; }

    private static readonly string[] SignableExtensions = ["dll", "exe", "sys"];

    private static readonly string[] SkipCopyExtensions = ["signinfo"];

    /// <summary>
    /// Initializes a new instance of the <see cref="OemInfResignLib"/> class.
    /// </summary>
    /// <param name="infFolderPath">Path to folder containing all infs to sign</param>
    /// <param name="destinationPath">Destination path for signed infs</param>
    /// <param name="oemScenario">Oem signing scenario name</param>
    /// <param name="fileExceptionsList">List containing file to be excluded from signing</param>
    public OemInfResignLib(string infFolderPath, string destinationPath, string? oemScenario, IEnumerable<string> fileExceptionsList)
    {
        if (destinationPath.Contains(infFolderPath))
        {
            throw new ArgumentOutOfRangeException(nameof(destinationPath), "Destination folder can not be under Source folder path");
        }

        InfFolderListToProcess = [];
        InfTargetArch = string.Empty;
        if (Directory.Exists(infFolderPath))
        {
            // Seek for Infs recursively
            SeekInfs(infFolderPath);
        }
        else
        {
            throw new DirectoryNotFoundException($"Unable to find or access the folder: {infFolderPath}");
        }

        if (InfFolderListToProcess.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(infFolderPath), $"{nameof(infFolderPath)} must have at least one folder with Inf packages");
        }

        // Make them distinct in case
        InfFolderListToProcess = InfFolderListToProcess.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        List<string> nonExistantFolders = InfFolderListToProcess.Where(folder => !Directory.Exists(folder)).ToList();
        if (nonExistantFolders.Count != 0)
        {
            throw new FileNotFoundException("Unable to find or access the following files:" + string.Join(";", nonExistantFolders));
        }

        OemScenario = oemScenario;

        if (!Directory.Exists(destinationPath))
        {
            Directory.CreateDirectory(destinationPath);
        }

        //Build the file exception list
        FileExceptionsList = [];
        if (fileExceptionsList is not null)
        {
            foreach (string fileException in fileExceptionsList)
            {
                //Use relative path and filename
                fileException.Replace(infFolderPath, "").TrimStart('\\');
                if (!string.IsNullOrWhiteSpace(fileException))
                {
                    FileExceptionsList.Add(fileException);
                }
            }
        }

        SignList = [];
        foreach (string inputInfFolder in InfFolderListToProcess)
        {
            // Get the current folder path relative to the root folder path
            string folder = inputInfFolder.Replace(infFolderPath, "").TrimStart('\\');

            string dest = Path.Combine(destinationPath, folder);
            SignList.Add(new ResignData(inputInfFolder, dest));
        }
    }

    /// <summary>
    /// Calls ResignItem for each file to be signed.
    /// </summary>
    public void Resign()
    {
        if (HashUtilPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(HashUtilPath)} cannot be null.");
        }
        if (Urtrun64Path is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(Urtrun64Path)} cannot be null.");
        }
        if (Inf2CatPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(Inf2CatPath)} cannot be null.");
        }
        if (OemScenario is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(OemScenario)} cannot be null.");
        }
        HashUtilWrapper hashUtil = new(HashUtilPath);
        SignerWrapper resign = new();
        Inf2CatWrapper inf2cat = new(Urtrun64Path, Inf2CatPath, InfTargetArch);

        if (Variables.FeatureFlag?.HasFeature(SigningFeature.SequentialSigning) == true)
        {
            foreach (ResignData data in SignList)
            {
                ResignItem(data, OemScenario, hashUtil, resign, inf2cat);
            }
        }
        else
        {
            // ESRP Client timeout is 3 hours, but there is basically no way we should take this long
            ParallelSafe.ForEach(
                SignList,
                tries: 5,
                tryTimeout: TimeSpan.FromHours(3),
                (t) => ResignItem(t, OemScenario, hashUtil, resign, inf2cat));
        }
    }

    /// <summary>
    /// Unpacks, signs and packs files.
    /// </summary>
    /// <param name="resignData">Contains source and destination path of files</param>
    /// <param name="oemScenario">Oem scenario name to signerWrapper under</param>
    /// <param name="hashUtil">Wrappper to HashUtil too</param>
    /// <param name="signerWrapper">Wrappper to Signer tool</param>
    /// <param name="inf2Cat">Wrappper to Inf2Cat tool</param>
    private void ResignItem(ResignData resignData, string oemScenario, HashUtilWrapper hashUtil, SignerWrapper signerWrapper, Inf2CatWrapper inf2Cat)
    {
        ResignPolicy resignPolicy = new(oemScenario);

        // Make a working folder under temp
        string workingFolder = Path.Combine(Variables.Temp, Guid.NewGuid().ToString());

        Log.Info($"Resigning '{resignData.Source}' to '{resignData.Destination}', via '{workingFolder}'");

        // Copy the inf folder to working folder
        DirectoryCopy(resignData.Source, workingFolder);

        // Get the list of files that need to be resigned
        string[] infFolderFiles = Directory.GetFiles(workingFolder);
        foreach (string file in infFolderFiles)
        {
            string ext = Path.GetExtension(file).Trim('.').ToLower();
            if (SignableExtensions.Contains(ext))
            {
                bool skipfile = false;
                // Check if the file is in the exception list
                foreach (string fileException in FileExceptionsList)
                {
                    if (file.EndsWith(fileException, StringComparison.InvariantCultureIgnoreCase))
                    {
                        Log.Info($"Found '{fileException}' in the exception list. Skipping signing");
                        skipfile = true;
                    }
                }
                if (!skipfile)
                {
                    // Get the scenario for each file
                    resignPolicy.StageResignFile(file, hashUtil);
                }
            }
        }

        // Resign files
        resignPolicy.ResignStagedFiles(signerWrapper);

        // Find all catalog files
        string[] catalogFiles = Directory.GetFiles(workingFolder, "*.cat");

        // If file is read-only, reset its attributes
        foreach (string? catalogFile in catalogFiles)
        {
            FileAttributes attributes = RetryFileHelper.GetFileAttributes(catalogFile, Log.InfoTelemetry);
            if ((attributes & System.IO.FileAttributes.ReadOnly) == System.IO.FileAttributes.ReadOnly)
            {
                RetryFileHelper.SetFileAttributes(catalogFile, attributes & ~System.IO.FileAttributes.ReadOnly, Log.InfoTelemetry);
            }
        }

        if (resignPolicy.FilesResigned)
        {
            // Rebuild catalogs in the folder
            Log.Info($"Regenerating catalogs in '{workingFolder}'");
            inf2Cat.Inf2Cat(workingFolder);
        }

        // Resign all catalog files
        foreach (string? catalogFile in catalogFiles)
        {
            // Sign the catalog file using the Windows System Component Verification
            signerWrapper.SignFile(catalogFile, "WindowsSystemComponent");
            Log.Info($"Resigned catalog file:'{catalogFile}'");
        }

        // Publish working directory to the output folder
        DirectoryCopy(workingFolder, resignData.Destination);
        Log.Info($"Resigned '{resignData.Source}' to '{resignData.Destination}'");
    }

    /// <summary>
    /// Utility method that traverses a directory tree seeking folders that contain Inf files.
    /// </summary>
    /// <param name="targetDirectory">The root of the directory tree to traverse</param>
    private void SeekInfs(string targetDirectory)
    {
        // Check if the directory contains Inf files.
        string[] infFilesInFolder = Directory.GetFiles(targetDirectory, "*.inf");
        if (infFilesInFolder.Length > 0)
        {
            InfFolderListToProcess.Add(targetDirectory);
        }

        // Recurse into subdirectories of this directory.
        string[] subdirectoryEntries = Directory.GetDirectories(targetDirectory);
        foreach (string subdirectory in subdirectoryEntries)
        {
            SeekInfs(subdirectory);
        }
    }

    /// <summary>
    /// Utility method that copies a source folder tree into the destination.
    /// </summary>
    /// <param name="sourceDirectory">The root path of the directory to be copied</param>
    /// <param name="targetDirectory">The path of the target directory</param>
    private void DirectoryCopy(string sourceDirectory, string targetDirectory)
    {
        LongDirectoryInfo dir = new(sourceDirectory);
        if (!dir.Exists)
        {
            throw new DirectoryNotFoundException($"Source directory does not exist or could not be found: {sourceDirectory}");
        }

        // If the destination directory doesn't exist, create it.
        if (!Directory.Exists(targetDirectory))
        {
            Directory.CreateDirectory(targetDirectory);
        }

        // Get the files in the directory and copy them to the new location.
        FileInfo[] files = dir.GetFiles();
        foreach (FileInfo file in files)
        {
            string ext = file.Extension.Trim('.').ToLower();
            if (!SkipCopyExtensions.Contains(ext))
            {
                string temppath = Path.Combine(targetDirectory, file.Name);
                file.CopyTo(temppath, true);
            }
        }

        // Recurse into subdirectories of this directory.
        LongDirectoryInfo[] subdirectoryEntries = dir.GetDirectories();
        foreach (LongDirectoryInfo subdir in subdirectoryEntries)
        {
            string temppath = Path.Combine(targetDirectory, subdir.Name);
            DirectoryCopy(subdir.FullName, temppath);

        }
    }
}