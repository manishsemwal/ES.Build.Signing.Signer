### InstallAzModuleOnSAW.ps1 ###
# This script installs the Az module on a SAW from the SAW Private NuGet Repository by executing the procedure 
# described at https://microsoft.sharepoint.com/sites/Security_Tools_Services/SitePages/SAS/Get-Packaging.aspx
# Run with -CheckUpdates if you want to make sure your installed version is up to date, but it can take a minute
# or two to complete the check.
# Do not attempt to install the Az module on a SAW with Install-Module. You will not like the result.

param (
    [switch]$CheckUpdates
)

function ExitIfEmpty {
    param (
        [string]$InputObject,
        [string]$ThingToGet
    )

    if ($InputObject.Count -eq 0) {
        Write-Error "Failed to get $ThingToGet. You may need to run gpupdate /force. Exiting."
        exit 1
    }
    write-host "$ThingToGet retrieved."
}

write-host "Importing PowerShellGet module..."
Import-Module PowerShellGet

Get-Module PowerShellGet                        | ExitIfEmpty -ThingToGet "PowerShellGet"
Get-Module PackageManagement                    | ExitIfEmpty -ThingToGet "PackageManagement"
Get-PackageProvider                             | ExitIfEmpty -ThingToGet "PackageProvider"
Get-PackageProvider -Name NuGet -ListAvailable  | ExitIfEmpty -ThingToGet "NuGet provider"

$psModPath = $env:PSModulePath -split ";" | Where-Object { $_ -like "*SAWPSModulePath" } | Select-Object -First 1
ExitIfEmpty -InputObject $psModPath -ThingToGet "PS module path"
Write-Host "PS module path is $psModPath"

if (Test-Path -Path "$psModPath\Az") {
    write-host "Az module found."
    if ($CheckUpdates) {
        $currentVersion = (Get-Module Az).Version
        write-host "Current version is $currentVersion. Checking for updates..."
        $latest = (Find-Module -Name "Az" -Repository SAW_Nuget_feed).Version
        Write-Host "Latest version is $latest."
        if ($latest -gt $currentVersion) {
            write-host "Updating to version $latest..."
            Save-Module -Name Az -Path $psModPath
        } else {
            write-host "No update needed."
        }
    }
} else {
    write-host "Saving Az module to PS module path..."
    Save-Module -Name Az -Path $psModPath
}

Write-Host "Importing Az module for current session..."
Import-Module -Name "Az" -DisableNameChecking
Get-Module Az | ExitIfEmpty -ThingToGet "Az module"
Write-Host "...Done."
