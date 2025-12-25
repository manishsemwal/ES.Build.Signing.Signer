// <copyright file="SignerWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Signs files with respective scenario via Authenticode signer command.
/// </summary>
public sealed class SignerWrapper
{
    /// <summary>
    /// Signs files in different scenarios.
    /// </summary>
    /// <param name="fileName">List of files to be signed</param>
    /// <param name="scenario">The scenario</param>
    public void SignFile(string fileName, string scenario)
    {
        SignFiles([fileName], scenario);
    }

    /// <summary>
    /// Signs files in different scenarios.
    /// </summary>
    /// <param name="fileNames">List of files to be signed</param>
    /// <param name="scenario">The scenario</param>
    /// <exception cref="SignerWrapperException"></exception>
    public void SignFiles(List<string> fileNames, string scenario)
    {
        // override phone scenarios with non-phone
        switch (scenario)
        {
            case "WpOem": scenario = "Whdv"; break;
            case "WpOemPageHash": scenario = "WhdvPage"; break;
            case "CSWP2FileHash": scenario = "MicrosoftCorporation"; break;
            case "WscvWpFileHash": scenario = "WindowsSystemComponent"; break;
            case "WscvWpPageHash": scenario = "WindowsSystemComponentPagehash"; break;
            case "HalWp": scenario = "HalExtension"; break;
        }

        string listFile = Utilities.GenerateUniqueTempFilePath();

        RetryFileHelper.WriteAllLines(listFile, fileNames, Log.InfoTelemetry);
        Log.Info($"Created {fileNames}, containing the list of files to be signed.");

        AuthenticodeSignCommand command = new()
        {
            ScenarioName = scenario,
            InputFile = true,
            Files = [listFile]
        };
        int returnCode = command.RunCommand();

        if (returnCode != 0)
        {
            // ReSharper disable once UseObjectOrCollectionInitializer
            throw new SignerWrapperException($"(Signing failed with code: {returnCode} and AuthenticodeScenario: {scenario}");
        }
    }
}