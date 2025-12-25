<#
.DESCRIPTION
    Downloads certificates from keyvault by running SignCertInstaller

.PARAMETER SignCertInstallerDirectoryPath
    The directory path for signcertinstaller where the exe is. This parameter is mandatory.

.PARAMETER OutputDirectory
    The directory path to put the files.    

.EXAMPLE
    winget install Microsoft.DotNet.SDK.8
    publish in Visual. dotnet publish broke for some reason for me after .net 8. You can use the publish button in VS right click the SCI project.
    other way was dotnet publish "D:\ES.Build.Signing.Signer\SignCertInstaller\Exe\SignCertInstaller\SignCertInstaller.csproj" -c Release -r win-x64 --self-contained true
    .\Pipelines\PackageCertificates.ps1 -SignCertInstallerDirectoryPath D:\ES.Build.Signing.Signer\SignCertInstaller\Exe\SignCertInstaller\bin\Release\Publish -OutputDirectory %temp%\SignCertInstaller\package

    NOTE! You need to run ./scripts/ImportAuthCertificate.ps1 to get the auth certificate if you don't have access to vault (error code -8 from SignCertInstaller)... requires elevation.
#>
param (
    [Parameter(Mandatory=$true)]
    [string]$SignCertInstallerDirectoryPath,
    [Parameter(Mandatory=$true)]
    [string]$OutputDirectory
)

$sessionName = "{0:yyyyMMddHHmmss}-{1}" -f [DateTime]::Now, (Get-Random -Maximum 9999)
$SignCertInstallerDirectoryPath = [Environment]::ExpandEnvironmentVariables($SignCertInstallerDirectoryPath)
$OutputDirectory = [Environment]::ExpandEnvironmentVariables($OutputDirectory)
$tempSignCertInstallerDirectory = [System.IO.Path]::Combine($env:TEMP, "SignCertInstaller")

# Set environment variables
$env:_BuildArch="amd64"
$env:_BuildType="fre"
$env:OSBuildToolsRoot = [System.IO.Path]::Combine($tempSignCertInstallerDirectory, $sessionName, "OSBuildToolsRoot")
Write-Host("OSBuildToolsRoot: $env:OSBuildToolsRoot")

if (-not [System.IO.Path]::IsPathRooted($SignCertInstallerDirectoryPath)) {
    Write-Error "SignCertInstallerDirectoryPath is not a valid path: $SignCertInstallerDirectoryPath"
    exit 123
}

if (-not [IO.Directory]::Exists($SignCertInstallerDirectoryPath)) {
    Write-Error "SignCertInstallerDirectoryPath does not exist at path: $SignCertInstallerDirectoryPath"
    exit 123
}

if (-not [System.IO.Path]::IsPathRooted($OutputDirectory)) {
    Write-Error "OutputDirectory is not a valid path: $OutputDirectory"
    exit 123
}

$signCertInstallerName = "signcertinstaller.exe"
$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

function ValidateFileExists {
    <#
    .DESCRIPTION
        The ValidateFileExists function validates a file path for proper format and checks if the file exists at that path. 

    .PARAMETER FilePath
        The file path to be checked. This should be a fully qualified path.

    .EXAMPLE
        ValidateFileExists -FilePath "C:\path\to\your\file.txt"
        Checks if the file at "C:\path\to\your\file.txt" exists and is at a valid path.
    #>

    param(
        [Parameter(Mandatory=$true)]
        [string]$FilePath
    )

    # Check if the file path is valid (properly formatted)
    if (-not [System.IO.Path]::IsPathRooted($FilePath)) {
        Write-Error "The provided file path is not valid: $FilePath"
        exit 2
    }

    # Check if the file exists
    if (-not [System.IO.File]::Exists($FilePath)) {
        Write-Error "The file does not exist: $FilePath"
        exit 2
    }
}


function Invoke-SignCertInstaller {
    <#
    .DESCRIPTION
    Creates a temporary output directory, sets up unique logging files based on the configuration, executes the Sign Certificate Installer executable with the given configuration, and logs the output and errors.

    .PARAMETER signCertInstallerExe
    The path to the Sign Certificate Installer executable.

    .PARAMETER configPath
    The configuration path to be passed to the executable.

    .EXAMPLE
    Invoke-SignCertInstaller -signCertInstallerExe "path\to\installer.exe" -configPath "path\to\config.json"
    #>

    param(
        [string]$signCertInstallerExe,
        [string]$configPath
    )

    # Create a temporary output directory
    $tempDirectoryGuid = ([Guid]::NewGuid().ToString())
    $tempLogOutputDirectory = [System.IO.Path]::Combine($tempSignCertInstallerDirectory, $sessionName, $tempDirectoryGuid, "Logs")
    Write-Host("tempLogOutputDirectory: $tempLogOutputDirectory")

    # Setup logging with unique names
    $configFileName = [System.IO.Path]::GetFileNameWithoutExtension($configPath)
    $outputLogSCI = [System.IO.Path]::Combine($tempLogOutputDirectory, "SCIOutput_${configFileName}_StdOut.log")
    $outputErrorLogSCI = [System.IO.Path]::Combine($tempLogOutputDirectory, "SCIOutput_${configFileName}_StdErr.log")

    # Create directory if it does not exist
    if(!(Test-Path -path $tempLogOutputDirectory)) {
        New-Item -ItemType Directory -Force -Path $tempLogOutputDirectory | Out-Null
    }

    $sciExeArgs = "/KeyVaultSetsConfiguration=$configPath"
    Write-Host("`n[EXECUTE]: $signCertInstallerExe $sciExeArgs`n")

    # Execute the process
    $process = Start-Process -FilePath "$signCertInstallerExe" -ArgumentList "$sciExeArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$outputLogSCI" -RedirectStandardError "$outputErrorLogSCI"

    # Log process output
    if (Test-Path -path $outputLogSCI) {
        Write-Host("[outputLogSCI]:")
        $outputLogText = [System.IO.File]::ReadAllText($outputLogSCI)
        if (-not [String]::IsNullOrWhiteSpace($outputLogText)) {
            Write-Host("$outputLogText")
        }
    }

    # Log process error
    if (Test-Path -path $outputErrorLogSCI) {
        Write-Host("[outputErrorLogSCI]:")
        $outputErrorLogText = [System.IO.File]::ReadAllText($outputErrorLogSCI)
        if (-not [String]::IsNullOrWhiteSpace($outputErrorLogText)) {
            Write-Host("$outputErrorLogText")
        }
    }

    Write-Host "[EXECUTE-COMPLETED]: SignCertInstaller has exited: $($process.HasExited), exit code: $($process.ExitCode)"

    # Handle specific exit codes
    if ($process.ExitCode -eq -8) {
        Write-Error("Failed(-8)... You may need to run ./scripts/ImportAuthCertificate.ps1 if you don't have access to vault, requires elevation.")
    }

    if ($process.ExitCode -ne 0) {
        Write-Error("SCI Execution failed with exit code: $($process.ExitCode)")
        exit $process.ExitCode
    }
}

function ValidateAndCopyFiles {
<#
.DESCRIPTION
    This function checks if the specified source directory exists and copies all files from it to a destination directory. It ensures there are at least 2 files in the source directory and creates the destination directory structure if necessary.

.PARAMETER SourceDirectory
    The source directory from which files will be validated and copied.

.PARAMETER DestinationDirectory
    The destination directory to which files will be copied.

.EXAMPLE
    ValidateAndCopyFiles -SourceDirectory "[temp]\SignCertInstaller\Certificates" -DestinationDirectory "[temp]\SignCertInstaller\PackageStaging"
    Validates that there are at least 2 files in "C:\Source" and copies them to "C:\Destination".
#>

    param (
        [string]$SourceDirectory,
        [string]$DestinationDirectory
    )

    Write-Host "ValidateAndCopyFiles files:"
    Write-Host "  SourceDirectory: $SourceDirectory"
    Write-Host "  DestinationDirectory: $DestinationDirectory"

    if (Test-Path -Path $SourceDirectory) {
        $files = [IO.Directory]::GetFiles($SourceDirectory, "*", [IO.SearchOption]::AllDirectories)
    } else {
        Write-Error "Directory not found: $SourceDirectory"
        return
    }

    # Spot check that we even have a cert and its certinfo to output directory and something did not go wrong
    if ($files.Count -lt 2) {
        Write-Error "Unexpected, there are less than 2 files in the $SourceDirectory directory. Missing certs..."
        return
    }

    for ($i = 0; $i -lt $files.Count; $i++) {
        $fileInfo = [IO.FileInfo]($files[$i])
        Write-Host ("[$($i+1)] $($fileInfo.FullName) (Size: $($fileInfo.Length) bytes)")
    }

    foreach ($file in $files) {
        $destinationPath = [Environment]::ExpandEnvironmentVariables(($file.ToLower().Replace($SourceDirectory.ToLower(), $DestinationDirectory.ToLower())))
        $destinationDir = [System.IO.Path]::GetDirectoryName($destinationPath)

        if (-not (Test-Path $destinationDir)) {
            [System.IO.Directory]::CreateDirectory($destinationDir) | Out-Null
        }

        if ($file -eq $destinationPath) {
            Write-Error "ERROR! Source '$file' and destination '$destinationPath' paths are the same. Fix your inputs for the DestinationDirectory parameter."
            exit 5000
        }

        Write-Host "[COPY] $( [System.IO.Path]::GetFileName($file) )`n  Source: $file`n  Destination: $destinationPath"
        [System.IO.File]::Copy($file, $destinationPath, $true)
    }
}

Write-Host ""
Write-Host "##[section]=============================================================================="
Write-Host "##[section] Execute $signCertInstallerName to download the certs from keyvault"
Write-Host "##[section]=============================================================================="
Write-Host ""

$signCertInstallerExe = [IO.Path]::Combine($SignCertInstallerDirectoryPath, $signCertInstallerName)
ValidateFileExists -FilePath $signCertInstallerExe

# Download test certificates to %temp%\SignCertInstaller\WindowsEsTestIngestion-Download
$keyvaultConfigurationFiles = [System.IO.Path]::Combine($SignCertInstallerDirectoryPath, "akvconfigurations")
$scaasConfigurationFiles = [System.IO.Path]::Combine($SignCertInstallerDirectoryPath, "SCaaS")

$configPathDownload = [System.IO.Path]::Combine($keyvaultConfigurationFiles, "WindowsEsTestIngestion-Download.json")
ValidateFileExists -FilePath $configPathDownload

Invoke-SignCertInstaller -signCertInstallerExe $signCertInstallerExe -configPath $configPathDownload

# Download SCaaS certificates to %temp%\SignCertInstaller\TouchdownIC-Download
$configPathTouchdownIC = [System.IO.Path]::Combine($scaasConfigurationFiles, "TouchdownIC-Download.json")
Invoke-SignCertInstaller -signCertInstallerExe $signCertInstallerExe -configPath $configPathTouchdownIC

Write-Host "`n[COMPLETED] Execute $signCertInstallerName to download the certs from keyvault ($($stopwatch.Elapsed.TotalSeconds.ToString('N2'))s)"
 
Write-Host ""
Write-Host "##[section]=============================================================================="
Write-Host "##[section] Verify and copy files to package staging directory"
Write-Host "##[section]=============================================================================="
Write-Host ""

# Copy test certificates to output directory
# Example: %temp%\SignCertInstaller\package
$windowsEsTestIngestionDownloadDirectory = [System.IO.Path]::Combine($env:TEMP, "SignCertInstaller", "WindowsEsTestIngestion-Download")
ValidateAndCopyFiles -SourceDirectory $windowsEsTestIngestionDownloadDirectory -DestinationDirectory $OutputDirectory

# Copy SCaaS certificates to output directory in seperate folder named SCaaS
# Example: %temp%\SignCertInstaller\package\scaas
$windowsEsTestIngestionDownloadDirectory_SCaaS = [System.IO.Path]::Combine($env:TEMP, "SignCertInstaller", "TouchdownIC-Download")
$OutputDirectorySCaaS=[System.IO.Path]::Combine($OutputDirectory, "SCaaS")
ValidateAndCopyFiles -SourceDirectory $windowsEsTestIngestionDownloadDirectory_SCaaS -DestinationDirectory $OutputDirectorySCaaS

Write-Host "`n[COMPLETED] Verify and copy files to output ($($stopwatch.Elapsed.TotalSeconds.ToString('N2'))s)`n"

Write-Host ""
Write-Host "##[section]=============================================================================="
Write-Host "##[section] Validate certificate install"
Write-Host "##[section]=============================================================================="
Write-Host ""

$ringedVpackDirectory = [System.IO.Path]::Combine($env:OSBuildToolsRoot, "Ringed", "AngrealVault")
ValidateAndCopyFiles -SourceDirectory $OutputDirectory -DestinationDirectory $ringedVpackDirectory 

$configPathInstallFromPackage = [System.IO.Path]::Combine($keyvaultConfigurationFiles, "WindowsEsIC.json")
ValidateFileExists -FilePath $configPathInstallFromPackage 
Invoke-SignCertInstaller -signCertInstallerExe $signCertInstallerExe -configPath $configPathInstallFromPackage

$configPathInstallFromPackage_SCaaS = [System.IO.Path]::Combine($scaasConfigurationFiles, "TouchDownIC.json")
ValidateFileExists -FilePath $configPathInstallFromPackage_SCaaS
Invoke-SignCertInstaller -signCertInstallerExe $signCertInstallerExe -configPath $configPathInstallFromPackage_SCaaS

Write-Host "`n[COMPLETED] Validate certificate install ($($stopwatch.Elapsed.TotalSeconds.ToString('N2'))s)`n"
exit 0