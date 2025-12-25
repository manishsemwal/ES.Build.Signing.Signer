param (
    [Parameter(Mandatory=$true)][string]$binaryOutputPath,
    [Parameter(Mandatory=$true)][string]$nuspecFilePath,
    [Parameter(Mandatory=$true)][string]$nuspecVersion,
    [Parameter(Mandatory=$true)][string]$gitCommitHash,
    [Parameter(Mandatory=$true)][string]$buildPlatform
)

$CSharpHelpersPowershell = @"

using System;
using System.IO;
using System.Text;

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
        /// <param name="buildPlatform">build platform - x86</param>
        public static void WriteNuspec(string binariesPath, string nuspecFilePath, string version, string gitCommitHash, string buildPlatform)
        {
            // Enumerate the files in the output directory and add them to the files in the nuspec
            StringBuilder files = new StringBuilder();
            string[] binaryFilePaths = Directory.GetFiles(binariesPath, "*.*", SearchOption.AllDirectories);
            foreach (string binaryFilePath in binaryFilePaths)
            {
                FileInfo binaryFileInfo = new FileInfo(binaryFilePath);
                string relativeDirectory = binaryFileInfo.DirectoryName.ToLowerInvariant().Replace(binariesPath.ToLowerInvariant(), string.Empty).Trim('\\');

                files.AppendFormat(@"{2}    <file src=""{0}"" target=""{1}"" />", binaryFileInfo.FullName, relativeDirectory, Environment.NewLine);
            }

            string nuspec = string.Format(@"<?xml version=""1.0"" encoding=""utf-8""?>
<package xmlns=""http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd"">
  <metadata>
    <id>ES.Build.Signing.SignCertInstaller.{3}</id> 
    <version>{0}</version>
    <title>ES.Build.Signing.SignCertInstaller</title>
    <authors>Microsoft</authors>
    <owners>Microsoft</owners>
    <requireLicenseAcceptance>false</requireLicenseAcceptance>
    <projectUrl>https://microsoft.visualstudio.com/OSGTools/_git/ES.Build.Signing.SignCertInstaller/commit/{1}</projectUrl>
    <description>SignCertInstaller: A tool used by Windows to install required certificate(s)</description>
    <copyright>(C) Microsoft Corporation. All rights reserved.</copyright>
    <language>en-us</language>
    <tags>Microsoft,Signing,Sign,Windows,SignCertInstaller,InstallCertificate</tags>
  </metadata>
  <files>{2}
  </files>
</package>
", version, gitCommitHash, files.ToString(), buildPlatform);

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
Write-Host("[Write Nuspec] Path:$nuspecFilePath, Version:$nuspecVersion, GitCommitHash:$gitCommitHash, BuildPlatform:$buildPlatform");
[Microsoft.Internal.Helpers.PowerShell.Nuget]::WriteNuspec($binaryOutputPath, $nuspecFilePath, $nuspecVersion, $gitCommitHash, $buildPlatform)

# Print contents for debugging
$nuspecContents = [System.IO.File]::ReadAllText($nuspecFilePath)
Write-Host ($nuspecContents | Out-String)