#This scripts calls the generated exe in pipeline for Malkier/Signcertinstaller to catch any dependencies/issues.

param(
[Parameter(Mandatory=$true)][string]$signCertInstallerExe,
[Parameter(Mandatory=$true)][string]$keyVaultConfigFile
)

Write-Host("------------------------------------------Signcertinstaller/Malkier call starts------------------------------------------")
#Signcertinstaller exe call, to be renamed as Malkier once updated
Write-Host("SignCertInstaller path: $signCertInstallerExe");
if(Test-Path -path $signCertInstallerExe) #Check if such exe exists
{
    $sciOutputDirectoryName = "SignCertInstaller" + [guid]::NewGuid()
    $sciOutputDirectory = Join-Path $env:TEMP $sciOutputDirectoryName
    Write-Host("sciOutputDirectory: $sciOutputDirectory");

    # Setup logging
    if(!(Test-Path -path $sciOutputDirectory)) #Check if folder exists
    {
        New-Item -ItemType Directory -Force -Path $sciOutputDirectory | Out-Null  #Creating folder 
    }
    $outputLogSCI= Join-Path $sciOutputDirectory "SCIBuilder_StdOut.txt"
    $outputErrorLogSCI= Join-Path $sciOutputDirectory "SCIBuilder_StdErr.txt"

    $sciExeArgs = "/KeyVaultSetsConfiguration=$keyVaultConfigFile /Action=Reinstall /UpdateTestCertificatesInPlace=false /Verbose=true"

    Write-Host("SIGNCERTINSTALLER EXE PATH WITH ARGS");
    Write-Host("$signCertInstallerExe $sciExeArgs");

    $env:OSBuildToolsRoot=Join-Path -Path $env:TEMP -ChildPath "TestData" | Join-Path -ChildPath "tools"
    $env:_BuildArch="amd64"
    $env:_BuildType="fre"
    #Call the exe with requried arguments and powersheel command for start-process arg additonially with output and error log path
    $process = Start-Process -FilePath "$signCertInstallerExe" -ArgumentList "$sciExeArgs" -PassThru -Wait -NoNewWindow -RedirectStandardOutput "$outputLogSCI" -RedirectStandardError "$outputErrorLogSCI"

    #Log process output for debugging
    if (Test-Path -path $outputLogSCI) #check if output file created after exe call
    {
        Write-Host("outputLogSCI content:")
        $outputLogText = [System.IO.File]::ReadAllText($outputLogSCI) #read content and write in pipeline logs
        Write-Host("$outputLogText");
    }

    #Log process Error as SCI logs output and error in Error file
    if (Test-Path -path $outputErrorLogSCI) #check if error file created after exe call
    {
        Write-Host("outputErrorLogSCI content:")
        $outputErrorLogText = [System.IO.File]::ReadAllText($outputErrorLogSCI) #read content and write in pipeline logs
        Write-Host("$outputErrorLogText");
    }
    Write-Host("process has exited: " + $process.HasExited)
    Write-Host("exit code: " + $process.ExitCode)  #log process variable output of start-process script

    if ($process.ExitCode -ne 0)
    {
        Write-Host("SCI Execution failed")
        exit $process.ExitCode
    }
}
else
{
    #Exe itself not present in the given path for executing test call
    Write-Host("Error: $signCertInstallerExe was not found... unable to call SignCertInstaller.exe");
    exit -1
}
Write-Host("------------------------------------------Signcertinstaller/Malkier call ends------------------------------------------")