using namespace System.IO;

[CmdletBinding()]

<# 
.DESCRIPTION 
This scripts calls the generated Tarvalon.cmd (which in turn calls signer.exe) from pipeline for testing signing (Test & Flight) and to catch any dependencies/issues.
Try catch block added for unhandled exception

.EXAMPLE
.\SignerExeTest.ps1 `
-tarvalonBinaryOutputPath C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64 `
-externalDirectoryOutputPath C:\ES.Build.Signing.Signer\ES.Build.Signing.Library\bin\x64\Debug\<target_framework>\external
#>

param(
    [Parameter(Mandatory=$true)][string]$tarvalonBinaryOutputPath,
    [Parameter(Mandatory=$true)][string]$externalDirectoryOutputPath
)

Function PrepareTestData
{
    <#
    .DESCRIPTION 
    This scripts prepare all the required test data files/folder for Tarvalon Integration test.
    It returns the required variables to be used for consecutive functions in parent workflow

    .EXAMPLE
    PrepareTestData 
    #>

    #Creating required Test folder & files
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $TarvalonFilesToSign = Join-Path $TarvalonTestData "FilesToSign.lst"
    $FilesToSignContent = Join-Path $TarvalonTestData "signer.exe"
    $CommandLineArgsFile = Join-Path $TarvalonTestData "CommandLineArgsTest.vars"
    $SignToolPath = Join-Path $externalDirectoryOutputPath "DesktopSigningTools\signtool.exe"
    $ObjectRoot = Join-Path $TarvalonTestData "obj\amd64fre"

    #This is common for WriteThumbprint and Authenticode Test signing.
    $CommandLineArgsContent = @"
/ObjectRoot:$ObjectRoot
/SourceRoot:$TarvalonTestData\src
/NTTree:$TarvalonTestData\bin 
/OSBuildToolsRoot:$TarvalonTestData\tools
/RazzleToolPath:$TarvalonTestData\razzletools
/BuildBranch:RS_ES_SIGNING_TEST
/ScenarioName:MicrosoftCorporation
/SigningPolicyName:Test
/Files:$TarvalonFilesToSign
/InputFile:true
/SignToolPath:$SignToolPath
/BuildArch:amd64
/BuildType:fre
"@

    #Create temp folder
    New-Item -ItemType Directory -Path $TarvalonTestData -Force
    
    #Create CommandLineArgsTest.vars file and write content
    New-Item -ItemType File -Path $CommandLineArgsFile -Force
    Set-Content -Path $CommandLineArgsFile $CommandLineArgsContent -Force

    #Copy signer.exe into temp folder for signing
    $SignerExe = Join-Path $tarvalonBinaryOutputPath "signer.exe"
    Copy-Item -Path $SignerExe -Destination $TarvalonTestData
    
    #Create FilesToSign.lst file and write content
    New-Item -ItemType File -Path $TarvalonFilesToSign -Force
    Set-Content -Path $TarvalonFilesToSign $FilesToSignContent -Force

    $TarValonOutputDirectoryName = "TarValon" + [guid]::NewGuid()
    $TarValonOutputDirectory = Join-Path $TarvalonTestData $TarValonOutputDirectoryName
    Write-Host "TarValonOutputDirectory: $TarValonOutputDirectory"
    # Setup logging
    if(-not (Test-Path -path $TarValonOutputDirectory)) #Check if folder exists
    {
        New-Item -ItemType Directory -Force -Path $TarValonOutputDirectory | Out-Null #Creating folder 
    }

    return @{
        TarValonOutputDirectory = $TarValonOutputDirectory
        CommandLineArgsFile = $CommandLineArgsFile
        SignToolPath = $SignToolPath
        FilesToSignContent = $FilesToSignContent
        TarvalonFilesToSign = $TarvalonFilesToSign
        TarvalonTestData = $TarvalonTestData
    }
}

Function WriteThumbPrints
{
    <#
    .DESCRIPTION 
    This scripts calls the Tarvalon.cmd with writethumbprints command.
    Prerequisite: Required Test data should be prepare ahead

    .EXAMPLE
    WriteThumbPrints `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64 `
    -CommandLineArgsFile "%Temp%\TarvalonTestData\CommandLineArgsTest.vars"
    #>
    Param
    (
         [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
         [string] $TarValonCmd,
         [Parameter(Mandatory=$true, HelpMessage="The path of config file.")]
         [string] $CommandLineArgsFile,
         [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
         [string] $TarValonOutputDirectory
    )
    Write-Host "TARVALON WRITETHUMBPRINTS COMMAND -- START."
    Write-host $CommandLineArgsFile

    $TarValonWriteThumbprintsOutputLog= Join-Path $TarValonOutputDirectory "TarValonWriteThumbprints_StdOut.txt"
    $TarValonWriteThumbprintsErrorLog= Join-Path $TarValonOutputDirectory "TarValonWriteThumbprints_StdErr.txt"

    $TarValonCmdArgs="writethumbprints ""@$CommandLineArgsFile""" # " acts as an escape sequence
    
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonWriteThumbprintsOutputLog" -RedirectStandardError "$TarValonWriteThumbprintsErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonWriteThumbprintsOutputLog -Message "TarValonWriteThumbprintsOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonWriteThumbprintsErrorLog -Message "TarValonWriteThumbprintsErrorLog content:"

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Writethumbprints failed. Further tests may fail due to cert thumbprint mismatch."$process.ExitCode
        exit $process.ExitCode
    }
    Write-Host "TARVALON WRITETHUMBPRINTS COMMAND -- END."
}

Function WriteExpirationDate
{
    <#
    .DESCRIPTION 
    This scripts calls the Tarvalon.cmd with writeexpirationdate command.
    Prerequisite: Required Test data should be prepare ahead

    .EXAMPLE
    WriteExpirationDate `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64 `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1"
    #>
    Param
    (
         [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
         [string] $TarValonCmd,
         [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
         [string] $TarValonOutputDirectory
    )
    Write-Host "TARVALON WRITEEXPIRATIONDATE COMMAND -- START."
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $TarvalonFilesToSign = Join-Path $TarvalonTestData "FilesToSign.lst"
    $SignToolPath = Join-Path $externalDirectoryOutputPath "DesktopSigningTools\signtool.exe"
    $CoseSignExePath = Join-Path $externalDirectoryOutputPath "CoseSignTool\CoseSignTool.exe"
    $VsixSignToolPath = Join-Path $externalDirectoryOutputPath "vsixsigntool\vsixsigntool.exe"
    $NuGetExePath = "c:\nuget\nuget.exe";
    $CacheSampleFilesPath = Join-Path $externalDirectoryOutputPath "CacheSampleFiles"

    $CommandLineArgsContent = @"
/ObjectRoot:$ObjectRoot
/SourceRoot:$TarvalonTestData\src
/NTTree:$TarvalonTestData\bin 
/OSBuildToolsRoot:$TarvalonTestData\tools
/RazzleToolPath:$TarvalonTestData\razzletools
/BuildBranch:RS_ES_SIGNING_TEST
/SigningPolicyName:Test
/SignToolPath:$SignToolPath
/BuildArch:amd64
/BuildType:fre
/CacheSampleFilesPath:$CacheSampleFilesPath
/CoseSignExePath:$CoseSignExePath
/VsixSignToolPath:$VsixSignToolPath
/NugetExePath:$NuGetExePath
"@

    $CommandLineArgsFile = Join-Path $TarvalonTestData "WriteExpirationDateCommandLineArgsTest.vars"
    Set-Content -Path $CommandLineArgsFile $CommandLineArgsContent -Force
    Write-host $CommandLineArgsFile

    $TarValonWriteExpirationDateOutputLog= Join-Path $TarValonOutputDirectory "TarValonWriteExpirationDate_StdOut.txt"
    $TarValonWriteExpirationDateErrorLog= Join-Path $TarValonOutputDirectory "TarValonWriteExpirationDate_StdErr.txt"

    $TarValonCmdArgs="writeexpirationdate ""@$CommandLineArgsFile""" # " acts as an escape sequence
    
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonWriteExpirationDateOutputLog" -RedirectStandardError "$TarValonWriteExpirationDateErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonWriteExpirationDateOutputLog -Message "TarValonWriteExpirationDateOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonWriteExpirationDateErrorLog -Message "TarValonWriteExpirationDateErrorLog content:"

    if ($process.ExitCode -ne 0)
    {
        Write-Error "WriteExpirationDate failed."$process.ExitCode
        exit $process.ExitCode
    }

    $invalidateCachePath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\invalidatecache"
    $cacheConfigPath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\cache.config"
    if (-not (Test-Path -path $invalidateCachePath))
    {
        Write-Error "WriteExpirationDate failed. Cannot find the invalidatecache file in the cache folder. $invalidateCachePath"
    }
    if (-not (Test-Path -path $cacheConfigPath))
    {
        Write-Error "WriteExpirationDate failed. Cannot find the config file in the cache folder. $cacheConfigPath"
    }

    Write-Host "TARVALON WRITEEXPIRATIONDATE COMMAND -- END."
}

Function InvokeTarvalonCacheEnabledInvalidateCacheIsUnreadAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonCacheEnabledInvalidateCacheIsUnreadAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    # Store the original content of the file
    $OriginalContent = Get-Content -Path $CommandLineArgsFile

    # Modify the content (append '/CacheEnabled:true' to the last line)
    $Content = $OriginalContent.Clone()
    $Content[-1] += "`n/CacheEnabled:true"
    $Content | Set-Content -Path $CommandLineArgsFile -Force

    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "InvalidateCacheIsUnread_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "InvalidateCacheIsUnread_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALIDATE CACHE UNREAD With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }

    # Reset the file contents to the original state
    $OriginalContent | Set-Content -Path $CommandLineArgsFile -Force

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALIDATE CACHE UNREAD With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonCacheEnabledInvalidateCacheIsReadAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonCacheEnabledInvalidateCacheIsReadAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    # Store the original content of the file
    $OriginalArgsFileContent = Get-Content -Path $CommandLineArgsFile

    # Modify the content (append '/CacheEnabled:true' to the last line)
    $Content = $OriginalArgsFileContent.Clone()
    $Content[-1] += "`n/CacheEnabled:true"
    $Content | Set-Content -Path $CommandLineArgsFile -Force

    # Overwrite the expiration date file with a future date so that the cache is invalidated
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $ExpirationDateFilePath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\expirationdate\TestSignOnly\MicrosoftCorporation"
    $OriginalExpirationDateFileContent = Get-Content -Path $ExpirationDateFilePath
    Set-Content -Path $ExpirationDateFilePath -Value "2027-05-16" -Force

    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "InvalidateCacheIsRead_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "InvalidateCacheIsRead_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALIDATE CACHE READ With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }

    # Reset the file contents to the original state
    $OriginalArgsFileContent | Set-Content -Path $CommandLineArgsFile -Force
    $OriginalExpirationDateFileContent | Set-Content -Path $ExpirationDateFilePath -Force

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALIDATE CACHE READ With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonCacheEnabledCacheIsOldAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonCacheEnabledCacheIsOldAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    # Store the original content of the file
    $OriginalArgsFileContent = Get-Content -Path $CommandLineArgsFile

    # Modify the content (append '/CacheEnabled:true' to the last line)
    $Content = $OriginalArgsFileContent.Clone()
    $Content[-1] += "`n/CacheEnabled:true"
    $Content | Set-Content -Path $CommandLineArgsFile -Force

    # Overwrite the expiration date file with an older date so that the cache is not invalidated
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $ExpirationDateFilePath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\expirationdate\TestSignOnly\MicrosoftCorporation"
    $OriginalExpirationDateFileContent = Get-Content -Path $ExpirationDateFilePath
    Set-Content -Path $ExpirationDateFilePath -Value "2023-05-16" -Force

    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "CacheIsOld_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "CacheIsOld_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH OLD CACHED DATE With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }

    # Reset the file contents to the original state
    $OriginalArgsFileContent | Set-Content -Path $CommandLineArgsFile -Force
    $OriginalExpirationDateFileContent | Set-Content -Path $ExpirationDateFilePath -Force

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH OLD CACHED DATE With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonCacheEnabledCacheDoesNotExistAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonCacheEnabledCacheDoesNotExistAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    # Store the original content of the file
    $OriginalArgsFileContent = Get-Content -Path $CommandLineArgsFile

    # Modify the content (append '/CacheEnabled:true' to the last line)
    $Content = $OriginalArgsFileContent.Clone()
    $Content[-1] += "`n/CacheEnabled:true"
    $Content | Set-Content -Path $CommandLineArgsFile -Force

    # Overwrite the expiration date file with a future date so that the cache is invalidated
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $ExpirationDateFilePath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\expirationdate\TestSignOnly\MicrosoftCorporation"
    $OriginalExpirationDateFileContent = Get-Content -Path $ExpirationDateFilePath
    Remove-Item -Path $ExpirationDateFilePath -Force

    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "CacheDoesNotExist_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "CacheDoesNotExist_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WHEN CACHE DOES NOT EXIST With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }

    # Reset the file contents to the original state
    $OriginalArgsFileContent | Set-Content -Path $CommandLineArgsFile -Force
    $OriginalExpirationDateFileContent | Set-Content -Path $ExpirationDateFilePath -Force

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WHEN CACHE DOES NOT EXIST With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonCacheEnabledCacheIsInvalidAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonCacheEnabledCacheIsInvalidAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    # Store the original content of the file
    $OriginalArgsFileContent = Get-Content -Path $CommandLineArgsFile

    # Modify the content (append '/CacheEnabled:true' to the last line)
    $Content = $OriginalArgsFileContent.Clone()
    $Content[-1] += "`n/CacheEnabled:true"
    $Content | Set-Content -Path $CommandLineArgsFile -Force

    # Overwrite the expiration date file with an invalid value
    $TarvalonTestData = Join-Path $env:TEMP "TestData"
    $ExpirationDateFilePath = Join-Path $TarvalonTestData "tools\.machinedata\amd64fre\signing\cache\expirationdate\TestSignOnly\MicrosoftCorporation"
    $OriginalExpirationDateFileContent = Get-Content -Path $ExpirationDateFilePath
    Set-Content -Path $ExpirationDateFilePath -Value "not datetime" -Force

    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "CacheIsInvalid_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "CacheIsInvalid_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALID CACHE With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }

    # Reset the file contents to the original state
    $OriginalArgsFileContent | Set-Content -Path $CommandLineArgsFile -Force
    $OriginalExpirationDateFileContent | Set-Content -Path $ExpirationDateFilePath -Force

    Write-Host "TARVALON AUTHENTICODE COMMAND CACHE ENABLED WITH INVALID CACHE With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonAuthenticodeTestSigning
{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Test sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonAuthenticodeTestSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\Tarvalon.cmd
    #>

    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's output folder to create output files and log the external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )
    #CommandLineArgsFile content is same for WriteThumbprint and signingtestdata  
    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "TarValonBuilder_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "TarValonBuilder_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON AUTHENTICODE COMMAND With SIGNINGPOLICY: TEST -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has been completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Test Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }
    Write-Host "TARVALON AUTHENTICODE COMMAND With SIGNINGPOLICY: TEST -- END."
}

Function InvokeTarvalonAuthenticodeFlightSigning
{
    <# 
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to Flight sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow

    .EXAMPLE
    InvokeTarvalonAuthenticodeFlightSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\signer.exe `
    -TarvalonTestData %Temp%\TarvalonTestData `
    -TarvalonFilesToSign %Temp%\TarvalonTestData\FilesToSign.lst
    #>
    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's folder to create output files and log during external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder with the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent,
        [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder.")]
        [string] $TarvalonTestData,
        [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder with the FilesToSign.lst used in config value.")]
        [string] $TarvalonFilesToSign
    )

    $TarValonOutputLog= Join-Path $TarValonOutputDirectory "TarValonBuilder_StdOut.txt"
    $TarValonErrorLog= Join-Path $TarValonOutputDirectory "TarValonBuilder_StdErr.txt"

    $TarValonCmdArgs="authenticode ""@$CommandLineArgsFile""" # " acts as an escape sequence

    $ESRPClientPath = Join-Path $externalDirectoryOutputPath "microsoft.esrpclient.x86\esrpclient.exe"
    $urtrunpath = Join-Path $env:BUILD_SOURCESDIRECTORY "ES.Build.Signing.Signer.Tests\TestData\PassParams.cmd"

    $CommandLineArgsContent = @"
/ObjectRoot:$TarvalonTestData\obj
/SourceRoot:$TarvalonTestData\src
/NTTree:$TarvalonTestData\bin
/OSBuildToolsRoot:$TarvalonTestData\buildtools
/RazzleToolPath:$TarvalonTestData\razzletools
/BuildArch:amd64
/BuildType:fre
/ScenarioName:MicrosoftCorporation
/SigningPolicyName:Flight
/SigningType:Test
/Files:$TarvalonFilesToSign
/InputFile:true
/EsrpDefaultConfig:$tarvalonBinaryOutputPath\ESRPConfig
/EsrpClientPath:$ESRPClientPath
/UrtRunPath:$urtrunpath
/SigningPolicyFile:Policy.esrpclient_dev_policy.xml
/EsrpPerformanceLogPath:$TarValonOutputDirectory
/EsrpFailedLogPath:$TarValonOutputDirectory
/SigningPrssEsrpClientAuthJson:ESRPConfig.authcerts.windows_dev_flight.list
"@

    Set-Content -Path $CommandLineArgsFile $CommandLineArgsContent -Force
    Write-Host "TARVALON AUTHENTICODE COMMAND With SIGNINGPOLICY: FLIGHT -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonOutputLog" -RedirectStandardError "$TarValonErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonOutputLog -Message "TarValonOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonErrorLog -Message "TarValonErrorLog content:"

    Write-Host "Verify process has completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Flight Signing call is success."
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- START."
        VerifyAuthenticodeSignedFile -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using signtool verify command, on the signed file -- END."
    }
    Write-Host "TARVALON AUTHENTICODE COMMAND With SIGNINGPOLICY: FLIGHT -- END."
}

Function VerifyAuthenticodeSignedFile
{
    <#
    .DESCRIPTION 
    #This scripts calls the signtool.exe verify command to check if the signed file(Test & Flight) is properly signed.
    The output is logged into output directory files and it searches for pre-defined output line, if not available its failed.

    .EXAMPLE
     VerifyAuthenticodeSignedFile `
     -TarValonOutputDirectory %Temp%\TarvalonTestData `
     -FilesToSignContent %Temp%\TarvalonTestData\signer.exe
    #>
    Param
    (
         [Parameter(Mandatory=$true, HelpMessage="The output directory path ,auto-created as part of parent script, is passed to create output/error files and log the external call.")]
         [string] $TarValonOutputDirectory,
         [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder with the file used for signing. Need the path for Verification call.")]
         [string] $FilesToSignContent
    )
    $TarValonSigningVerifyOutputLog= Join-Path $TarValonOutputDirectory "TarValonSigningVerifyFlight_StdOut.txt"
    $TarValonSigningVerifyErrorLog= Join-Path $TarValonOutputDirectory "TarValonSigningVerifyFlight_StdErr.txt"

    $SignToolPath = Join-Path $externalDirectoryOutputPath "DesktopSigningTools\signtool.exe"

    #Call the exe with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$SignToolPath" -ArgumentList "verify /pa /v $FilesToSignContent" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonSigningVerifyOutputLog" -RedirectStandardError "$TarValonSigningVerifyErrorLog"

    Write-Host "Verify process has completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        if (Test-Path -path $TarValonSigningVerifyErrorLog) #check if error log file present
        {
            $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyErrorLog)
            Write-Error "$outputErrorLogText" #Read output error log and write pipeline
        }
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        if (Test-Path -path $TarValonSigningVerifyOutputLog) #check if output log file present
        {
            $content =  Get-content $TarValonSigningVerifyOutputLog -Tail 6
            if($content[0].substring($content[0].IndexOf(":")+1)="0")
            {
                Write-Host "Successfully verified signer.exe signed file."
            }
            else
            {
                Write-Error "Execution failed: "$process.ExitCode
                Write-Error "Verification unsuccessfull for signer.exe signed file."
                $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyOutputLog)
                Write-Error "Output file content: $outputErrorLogText" #Read output error log and write pipeline
                $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyErrorLog)
                Write-Error "Error file content: $outputErrorLogText" #Read output error log and write pipeline
                exit -1
            }
        }
    }
}

Function PrepareTestDataForStrongName
{
    <#
    .DESCRIPTION 
    This scripts prepare all the required test data files/folder for Tarvalon Integration test of StrongNameSigning.
    It returns the required variables to be used for consecutive function in parent workflow

    .EXAMPLE
    PrepareTestDataForStrongName
    #>
  
    #Forming testdata
    $TarvalonTestData = Join-Path $env:TEMP "TarvalonTestData"
    $FilesToSignPath = Join-Path $TarvalonTestData "FilesToSign.lst"
    $FilesToSignContent = Join-Path $TarvalonTestData "ES.Build.Signing.Signer.Tests.dll"
    $CommandLineArgsFile = Join-Path $TarvalonTestData "CommandLineArgsTest.vars"
    $snPath = Join-Path $externalDirectoryOutputPath "microsoft.esrpclient.x86\win10.x86\sn.exe"
    $ObjectRoot = Join-Path $TarvalonTestData "obj\amd64fre"
    $TestDataPath = Join-Path $env:BUILD_SOURCESDIRECTORY "ES.Build.Signing.Signer.Tests\TestData" 
    $VersionsFilePath = Join-Path $TestDataPath "TestVersions.xml"
    $CommandLineArgsContent = @"
/ObjectRoot:$ObjectRoot
/SourceRoot:$TarvalonTestData\src
/NTTree:$TarvalonTestData\bin
/OSBuildToolsRoot:$TarvalonTestData\buildtools
/RazzleToolPath:$TarvalonTestData\razzletools
/BuildBranch:RS_ES_SIGNING_TEST
/BuildArch:amd64
/BuildType:fre
/Files:$FilesToSignPath
/UrtVersion:4
/SigningType:FlightSignAlways
/Key:windows
/InputFile:true
/SigningPolicyName:Flight
/SnToolPath:$snPath
/VersionsFilePath:$VersionsFilePath
/KeyFileSearchPaths:$TestDataPath
/WindowsAlternateKey:StrongNameTest
"@

    #Create CommandLineArgsTest.vars file and write content
    New-Item -ItemType File -Path $CommandLineArgsFile -Force
    Set-Content -Path $CommandLineArgsFile $CommandLineArgsContent -Force

    #Copy Tests.dll (which is built with sign assembly, delay sign as true) into temp folder for signing
    $TestsDll = Join-Path $env:BUILD_SOURCESDIRECTORY "ES.Build.Signing.Signer.Tests\bin\Release\net10.0\ES.Build.Signing.Signer.Tests.dll"
    Copy-Item -Path $TestsDll -Destination $TarvalonTestData

    #Create FilesToSign.lst file and write content
    New-Item -ItemType File -Path $FilesToSignPath -Force
    Set-Content -Path $FilesToSignPath $FilesToSignContent -Force

    return @{
        CommandLineArgsFile = $CommandLineArgsFile;
        FilesToSignContent = $FilesToSignContent;
    }
}

Function InvokeStrongNameFlightSigning{
    <#
    .DESCRIPTION 
    This function calls the Tarvalon.cmd to StrongName Flight sign the mentioned file passed on with config values.
    All the testdata file(s) and their content are created ahead in the parent workflow. Using the same output folder as of previous signer calls.

    .EXAMPLE
    InvokeStrongNameFlightSigning `
    -TarValonCmd C:\ES.Build.Signing.Signer\TarValon\bin\x64\Debug\<target_framework>\win-x64\TarValon.cmd `
    -CommandLineArgsFile %Temp%\TarvalonTestData\CommandLineArgsTest.vars `
    -TarValonOutputDirectory %Temp%\TarvalonTestData\TarValonfa3a9e18-e0ef-4d6a-b301-9fd20a5c81b1 `
    -FilesToSignContent %Temp%\TarvalonTestData\ES.Build.Signing.Signer.Tests.dll
    #>
    Param
    (
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon.cmd.")]
        [string] $TarValonCmd,
        [Parameter(Mandatory=$true, HelpMessage="The config file path")]
        [string] $CommandLineArgsFile,
        [Parameter(Mandatory=$true, HelpMessage="The directory path of Tarvalon Test data's folder to create output files and log during external calls.")]
        [string] $TarValonOutputDirectory,
        [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder with the file used for signing. Need the path for Verification call.")]
        [string] $FilesToSignContent
    )

    $TarValonSNOutputLog= Join-Path $TarValonOutputDirectory "TarValonSN_StdOut.txt"
    $TarValonSNErrorLog= Join-Path $TarValonOutputDirectory "TarValonSN_StdErr.txt"

    $TarValonCmdArgs="strongname ""@$CommandLineArgsFile""" # " acts as an escape sequence

    Write-Host "TARVALON STRONG NAME COMMAND With SIGNINGPOLICY: FLIGHT -- START."

    #Call the cmd with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$TarValonCmd" -ArgumentList "$TarValonCmdArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonSNOutputLog" -RedirectStandardError "$TarValonSNErrorLog"

    WriteProcessOutputLogToConsole -FileToRead $TarValonSNOutputLog -Message "TarValonSNOutputLog content:"
    WriteProcessOutputLogToConsole -FileToRead $TarValonSNErrorLog -Message "TarValonSNErrorLog content:"

    Write-Host "Verify process has completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: "$process.ExitCode
        exit $process.ExitCode
    }
    else
    {
        Write-Host "Strong Name Signing call is success."
        Write-Host "Proceeding to verify using sn.exe on the signed assembly -- START."
        VerifyStrongNameSigning -TarValonOutputDirectory $TarValonOutputDirectory -FilesToSignContent $FilesToSignContent
        Write-Host "Proceeding to verify using sn.exe on the signed assembly -- END."
    }
    Write-Host "TARVALON STRONG NAME COMMAND With SIGNINGPOLICY: FLIGHT -- END."
}

Function VerifyStrongNameSigning
{
    <#
    .DESCRIPTION 
    #This scripts calls the sn.exe with "-vf" command to verify if the strong name signed assembly is properly signed.
    The output is logged into output directory files and it searches for an expected output line, if its not available verification is failed.

    .EXAMPLE
     VerifyStrongNameSigning `
     -TarValonOutputDirectory %Temp%\TarvalonTestData `
     -FilesToSignContent %Temp%\TarvalonTestData\ES.Build.Signing.Signer.Tests.dll
    #>
    Param
    (
         [Parameter(Mandatory=$true, HelpMessage="The output directory path ,auto-created as part of parent script, is passed to create output/error files and log the external call.")]
         [string] $TarValonOutputDirectory,
         [Parameter(Mandatory=$true, HelpMessage="The file path of Tarvalon Test data's folder with the file used for signing. Need the path for Verification call.")]
         [string] $FilesToSignContent
    )
    
    $TarValonSigningVerifyOutputLog= Join-Path $TarValonOutputDirectory "TarValonSNSigningVerifyFlight_StdOut.txt"
    $TarValonSigningVerifyErrorLog= Join-Path $TarValonOutputDirectory "TarValonSNSigningVerifyFlight_StdErr.txt"
    $SNPath = Join-Path $externalDirectoryOutputPath "microsoft.esrpclient.x86\win10.x86\sn.exe"

    #Call the exe with required arguments and powershell command for start-process arg additionally with output and error log path
    $process = Start-Process -FilePath "$SNPath" -ArgumentList "-vf $FilesToSignContent" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$TarValonSigningVerifyOutputLog" -RedirectStandardError "$TarValonSigningVerifyErrorLog"

    Write-Host "Verify process has completed: "$process.HasExited
    Write-Host "Exit code: "$process.ExitCode #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Error "Execution failed: $($process.ExitCode)"        
        $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyOutputLog)
        Write-Error "Output file content: $outputErrorLogText" #Read output error log and write pipeline        
        $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyErrorLog)
        Write-Error "Error file content: $outputErrorLogText" #Read output error log and write pipeline                
        exit $process.ExitCode
    }
    else
    {
        if (Test-Path -path $TarValonSigningVerifyOutputLog) #check if output log file present
        {
            $content =  Get-content $TarValonSigningVerifyOutputLog
            if($content[0]="Assembly $FilesToSignContent is valid")
            {
                Write-Host "Successfully verified assembly signed file."
            }
            else
            {
                Write-Error "Verification unsuccessfull for assembly signed file."
                $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyOutputLog)
                Write-Error "Output file content: $outputErrorLogText" #Read output error log and write pipeline
                $outputErrorLogText = [File]::ReadAllText($TarValonSigningVerifyErrorLog)
                Write-Error "Error file content: $outputErrorLogText" #Read output error log and write pipeline
                Write-Error "Execution failed: "$process.ExitCode
                exit -1
            }
        }
        else
        {
            Write-Error "No output file found for unsuccessfully strong name signing verification call."
        }
    }
}

# Function to read file which contains the process output, if it exists and write its contents to console with some message.
Function WriteProcessOutputLogToConsole
{
    Param
    (
         [Parameter(Mandatory=$true, HelpMessage="File whose contents should be read.")]
         [string] $FileToRead,
         [Parameter(Mandatory=$true, HelpMessage="Message to be written before dumping the file contents.")]
         [string] $Message
    )

    if (Test-Path $FileToRead)
    {
        $content = [System.IO.File]::ReadAllText($FileToRead)
        Write-Host "$Message"
        Write-Host "$content"
    }
}

#TarValon cmd integration test call main script/Parent workflow
Write-Host "------------------------------------------Tarvalon call starts------------------------------------------"
try
{
    $TarValonCmd = Join-Path $tarvalonBinaryOutputPath 'TarValon.cmd'
    Write-Host "TarValonCmd path: $TarValonCmd"
    if(Test-Path -path $TarValonCmd)
    {
        $TestData = PrepareTestData

        Write-Host "Start: WriteThumbPrints"
        WriteThumbPrints `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory

        Write-Host "Start: WriteExpirationDate"
        WriteExpirationDate `
            -TarValonCmd $TarValonCmd `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory

        Write-Host "Start: InvokeTarvalonCacheEnabledInvalidateCacheIsUnreadAuthenticodeTestSigning"
        InvokeTarvalonCacheEnabledInvalidateCacheIsUnreadAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonCacheEnabledInvalidateCacheIsReadAuthenticodeTestSigning"
        InvokeTarvalonCacheEnabledInvalidateCacheIsReadAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonCacheEnabledCacheIsOldAuthenticodeTestSigning"
        InvokeTarvalonCacheEnabledCacheIsOldAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonCacheEnabledCacheIsInvalidAuthenticodeTestSigning"
        InvokeTarvalonCacheEnabledCacheIsInvalidAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonCacheEnabledCacheDoesNotExistAuthenticodeTestSigning"
        InvokeTarvalonCacheEnabledCacheDoesNotExistAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonAuthenticodeTestSigning"
        InvokeTarvalonAuthenticodeTestSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent

        Write-Host "Start: InvokeTarvalonAuthenticodeFlightSigning"
        InvokeTarvalonAuthenticodeFlightSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestData.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestData.FilesToSignContent `
            -TarvalonFilesToSign $TestData.TarvalonFilesToSign `
            -TarvalonTestData $TestData.TarvalonTestData

        $TestDataSN = PrepareTestDataForStrongName

        Write-Host "Start: InvokeStrongNameFlightSigning"
        InvokeStrongNameFlightSigning `
            -TarValonCmd $TarValonCmd `
            -CommandLineArgsFile $TestDataSN.CommandLineArgsFile `
            -TarValonOutputDirectory $TestData.TarValonOutputDirectory `
            -FilesToSignContent $TestDataSN.FilesToSignContent
    }
    else
    {
        Write-Error "Error: $TarValonCmd was not found... unable to call Tarvalon.cmd"
        exit -1
    }
}
catch
{
    Write-Error "An unhandled exception occurred. Details below:  `n$($_.Exception.Message)" # `n --> new line feed
    exit -1
}
Write-Host "------------------------------------------Tarvalon call ends------------------------------------------"
