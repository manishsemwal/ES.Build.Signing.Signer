param (
    [Parameter(Mandatory=$true)][string]$binaryOutputPath,
    [Parameter(Mandatory=$true)][string]$nuspecFilePath,
    [Parameter(Mandatory=$true)][string]$nuspecVersion
)

$gitCommitHash = $env:BUILD_SOURCEVERSION

$CSharpHelpersPowershell = @"

using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Microsoft.Internal.Helpers.PowerShell
{
    /// <summary>
    /// Class used for interacting with Nuget
    /// </summary>
    public static class Nuget
    {
        /// <summary>
        /// Write nuspec
        /// </summary>
        /// <param name="binariesPath">The path to the binaries to add to the nuspec</param>
        /// <param name="nuspecFilePath">The output nuspec file path</param>
        /// <param name="version">The version, nuget has very specific version rules, see nuspec documentation</param>
        /// <param name="gitCommitHash">The git commit hash</param>
        public static void WriteNuspec(string binariesPath, string nuspecFilePath, string version, string gitCommitHash)
        {
            if (!Path.IsPathRooted(binariesPath))
            {
                throw new ArgumentException("binariesPath must be an absolute path");
            }

            // Enumerate the files in the output directory and add them to the files in the nuspec
            StringBuilder files = new StringBuilder();
            string[] binaryFilePaths = Directory.GetFiles(binariesPath, "*.dll", SearchOption.AllDirectories);
            List<string> allCopyFiles = new List<string>(binaryFilePaths);
            string[] additionallyAllowedExtension = new string[] { ".pdb", ".xml", ".deps.json", ".config" };
            
            // add additional files to copy
            foreach (string binaryFilePath in binaryFilePaths)
            {
                FileInfo binaryFileInfo = new FileInfo(binaryFilePath);
                string assemblyNoExtension = Path.GetFileNameWithoutExtension(binaryFileInfo.Name);
                foreach (string extension in additionallyAllowedExtension)
                {
                    string file = Path.Combine(binaryFileInfo.DirectoryName, assemblyNoExtension + extension);
                    if (File.Exists(file))
                    {
                        allCopyFiles.Add(file);
                    }
                }
            }

            // Add all eligible files to the nuspec
            foreach (string filePath in allCopyFiles)
            {
                FileInfo fileInfo = new FileInfo(filePath);
                string relativeDirectory = fileInfo.DirectoryName.ToLowerInvariant().Replace(binariesPath.ToLowerInvariant(), string.Empty).Trim('\\');

                files.AppendFormat(@"{2}    <file src=""{0}"" target=""{1}"" />", fileInfo.FullName, relativeDirectory, Environment.NewLine);
            }

            string nuspec = string.Format(@"<?xml version=""1.0"" encoding=""utf-8""?>
<package xmlns=""http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd"">
  <metadata>
    <id>ES.Build.EsrpGatewayWrapper.Bins</id> 
    <version>{0}</version>
    <title>ES.Build.EsrpGatewayWrapper.Bins</title>
    <authors>Microsoft</authors>
    <owners>Microsoft</owners>
    <requireLicenseAcceptance>false</requireLicenseAcceptance>
    <projectUrl>https://microsoft.visualstudio.com/OSGTools/_git/ES.Build.Signing.Signer/commit/{1}</projectUrl>
    <description>A library for digest signing manifests using ESRP.Gateway.Client. This version includes all external assemblies. Useful when working in environments without a NuGet manager</description>
    <copyright>(C) Microsoft Corporation. All rights reserved.</copyright>
    <language>en-us</language>
    <tags>Microsoft,Signing,Sign,Windows,ESRP</tags>
  </metadata>
  <files>{2}
  </files>
</package>
", version, gitCommitHash, files.ToString());

            File.WriteAllText(nuspecFilePath, nuspec, Encoding.UTF8);
        }
    }
}
"@

# Register the type
if (-not ('Microsoft.Internal.Helpers.PowerShell.Nuget' -as [type]))
{
    Add-Type -TypeDefinition $CSharpHelpersPowershell
}

# Create nuspec file
Write-Host("[Write Nuspec] Path:$nuspecFilePath, Version:$nuspecVersion, GitCommitHash:$gitCommitHash");
[Microsoft.Internal.Helpers.PowerShell.Nuget]::WriteNuspec($binaryOutputPath, $nuspecFilePath, $nuspecVersion, $gitCommitHash)

# Print contents for debugging
$nuspecContents = [System.IO.File]::ReadAllText($nuspecFilePath)
Write-Host ($nuspecContents | Out-String)