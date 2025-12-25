// <copyright file="OemCabResignLib.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Urtrun Util

namespace ES.Build.Signing.Library.OemCabResign;
using ES.Build.Signing.Utilities;

/// <summary>
/// A wrapper class for resigning cab file. Unpacks the cab files, generate .cat file for its content, sign the .cat file, packs it back and resign the packed file.
/// </summary>
public class OemCabResignLib
{
    private List<ResignData> SignList { get; set; }

    /// <summary>
    /// Gets or sets path to hashutil tool.
    /// </summary>
    public string? HashUtilPath { get; set; }

    /// <summary>
    /// Gets or sets path to makecat.exe.
    /// </summary>
    public string? MakeCatPath { get; set; }

    private string OemScenario { get; set; }

    /// <summary>
    /// Gets or sets path to pkgsigntool.exe.
    /// </summary>
    public string? PkgSignToolPath { get; set; }

    /// <summary>
    /// Gets or sets path to urtrun.cmd.
    /// </summary>
    public string? UrtrunPath { get; set; }

    private static readonly string[] UnsignableExtensions = ["cer", "der", "p7b", "p7"];

    /// <summary>
    /// Initializes a new instance of the <see cref="OemCabResignLib"/> class.
    /// </summary>
    /// <param name="cabList">List of files containing all cabs to sign</param>
    /// <param name="destination">Destination path for signed cabs</param>
    /// <param name="oemScenario">Oem signing scenario name</param>
    public OemCabResignLib(IEnumerable<string> cabList, string destination, string oemScenario)
    {
        ArgumentNullException.ThrowIfNull(cabList);
        if (string.IsNullOrWhiteSpace(destination))
        {
            throw new ArgumentNullException($"{nameof(destination)} can't be null or empty");
        }
        List<string> cabsToSign = [];
        foreach (string cab in cabList)
        {
            if (cab.Contains('*'))
            {
                cabsToSign.AddRange(Directory.GetFiles(cab));
            }
            else
            {
                cabsToSign.Add(cab);
            }
        }

        if (cabsToSign.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cabList), $"{nameof(cabList)} must have at least one item");
        }

        // Make them distinct in case
        cabsToSign = cabsToSign.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        List<string> nonExistantFiles = cabsToSign.Where(file => !RetryFileHelper.FileExists(file)).ToList();
        if (nonExistantFiles.Count != 0)
        {
            throw new FileNotFoundException("Unable to find or access the following files:" + string.Join(";", nonExistantFiles));
        }

        if (!Directory.Exists(destination))
        {
            Directory.CreateDirectory(destination);
        }

        SignList = [];
        foreach (string inputCab in cabsToSign)
        {
            string dest = Path.Combine(destination, Path.ChangeExtension(Path.GetFileName(inputCab), "cab"));
            SignList.Add(new ResignData(inputCab, dest));
        }
        OemScenario = oemScenario;
    }

    /// <summary>
    /// Performs cab resign.
    /// </summary>
    public void Resign()
    {
        if (HashUtilPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(HashUtilPath)} cannot be null.");
        }
        if (UrtrunPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(UrtrunPath)} cannot be null.");
        }
        if (MakeCatPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(MakeCatPath)} cannot be null.");
        }
        if (PkgSignToolPath is null)
        {
            throw new SignerException($"Cannot {nameof(Resign)}, {nameof(PkgSignToolPath)} cannot be null.");
        }
        HashUtilWrapper hashUtil = new(HashUtilPath);
        SignerWrapper resign = new();
        MakeCatWrapper makecat = new(MakeCatPath);
        PackageSignToolWrapper packagesign = new(UrtrunPath, PkgSignToolPath);

        if (Variables.FeatureFlag?.HasFeature(SigningFeature.SequentialSigning) == true)
        {
            foreach (ResignData data in SignList)
            {
                ResignItem(data, OemScenario, hashUtil, resign, makecat, packagesign);
            }
        }
        else
        {
            // ESRP Client timeout is 3 hours, but there is basically no way we should take this long
            ParallelSafe.ForEach(
                collection: SignList,
                tries: 5,
                tryTimeout: TimeSpan.FromHours(3),
                (t) => ResignItem(t, OemScenario, hashUtil, resign, makecat, packagesign));
        }
    }

    /// <summary>
    /// Performs cab signing.
    /// </summary>
    /// <param name="resignData">Contains source and destination path of files</param>
    /// <param name="oemScenario">Oem scenario name to signerWrapper under</param>
    /// <param name="hashUtil">Wrappper to HashUtil tool</param>
    /// <param name="signerWrapper">Wrappper to Signer tool</param>
    /// <param name="makeCat">Wrappper to MakeCat tool</param>
    /// <param name="packagesign">Wrappper to PackageSign tool</param>
    private void ResignItem(ResignData resignData, string oemScenario, HashUtilWrapper hashUtil, SignerWrapper signerWrapper, MakeCatWrapper makeCat, PackageSignToolWrapper packagesign)
    {
        ResignPolicy resignPolicy = new(oemScenario);

        // Make a working folder under temp
        string workingFolder = Path.Combine(Variables.Temp, Guid.NewGuid().ToString());

        Log.Info($"Resigning '{resignData.Source}' to '{resignData.Destination}' via '{workingFolder}'");

        // Crack the cab to working folder
        packagesign.Unpack(resignData.Source, workingFolder);

        // Get the list of files that need to be resigned
        string[] lines = RetryFileHelper.ReadAllLines(Path.Combine(workingFolder, "embedded_sign.csv"), Log.InfoTelemetry);

        // Get the scenario for each file
        foreach (string? file in lines)
        {
            string ext = Path.GetExtension(file).Trim('.').ToLower();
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
        makeCat.MakeCat(Path.Combine(workingFolder, "content.cdf"));

        // signerWrapper catalog
        signerWrapper.SignFile(Path.Combine(workingFolder, "update.cat"), "WindowsSystemComponent");

        // Rebuild cab
        packagesign.Pack(workingFolder, resignData.Destination);

        // Sign the cab using the scenario that matches to COPS id 401 from signpkgs.cmd
        signerWrapper.SignFile(resignData.Destination, "MicrosoftCorporation");

        Log.Info($"Resigned '{resignData.Source}' to '{resignData.Destination}'");
    }
}