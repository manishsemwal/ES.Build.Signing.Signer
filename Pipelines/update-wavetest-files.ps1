<#
.SYNOPSIS
    This script updates the contents of OSBuildTools.Manifest and ToolPaths.json files.

.DESCRIPTION
    The script reads the contents of the specified source file and ToolPaths.json.
    It then removes lines starting with # and // from the source file, replaces specific placeholders with new values, and updates the contents of the destination files.

.PARAMETER sourceFilePath
    The path to the source manifest file.

.PARAMETER destinationFilePath
    The path to the destination manifest file where the updated contents will be written.

.PARAMETER toolPathsFilePath
    The path to the ToolPaths.json file to be updated.

.EXAMPLE
    .\update-files.ps1 -sourceFilePath "C:\path\to\source.man" -destinationFilePath "C:\path\to\destination.man" -toolPathsFilePath "C:\path\to\ToolPaths.json"
#>

param (
    [Parameter(Mandatory=$true)]
    [string]$sourceFilePath,

    [Parameter(Mandatory=$true)]
    [string]$destinationFilePath,

    [Parameter(Mandatory=$true)]
    [string]$toolPathsFilePath
)

try {
    $fileContents = Get-Content -Path $sourceFilePath -Raw
    Write-Host "Original manifest contents"
    Write-Host $fileContents

    $toolPathsContent = Get-Content -Path $toolPathsFilePath -Raw
    Write-Host "Original ToolPaths.json contents"
    Write-Host $toolPathsContent
}
catch {
    Write-Host "Error reading file: $_"
    exit 1
}

# Remove lines starting with # and //
$fileContents = $fileContents -split "`n" | Where-Object { $_ -notmatch '^\s*(#|//)' } | Out-String
# Update manifest contents with new TheWays vpacks
$updatedContents = $fileContents -replace ([regex]::Escape('$(TargetPath)')), '$(OSBuildToolsRoot)\TempTheWays'
$updatedContents = $updatedContents -replace "https://microsoft.artifacts.visualstudio.com/DefaultCollection/", "`$(`MSASURI)"

$newItem = [ordered]@{
    "SymbolicName" = "THEWAYSDIR"
    "CommandString" = "Env(OSBuildToolsRoot)\TempTheWays"
}

try {
    # Add TheWays VPack entry to 'OSBuildTools.Manifest'
    Add-Content -Path $destinationFilePath -Value $updatedContents
    $finalContents = Get-Content -Path $destinationFilePath -Raw
    Write-Host "Updated manifest contents"
    Write-Host $finalContents
    
    # Add 'THEWAYSDIR' entry to 'ToolPaths.json'
    $toolPathsContents = Get-Content -Path $toolPathsFilePath
    $toolPathsContents = $toolPathsContents | Where-Object { $_ -notmatch '^ *//' }
    $toolPathsContents = $toolPathsContents | ConvertFrom-Json
    $toolPathsContents += $newItem
    $toolPathsContents | ConvertTo-Json | Set-Content $toolPathsFilePath
    $finaltoolPathsContents = Get-Content -Path $toolPathsFilePath -Raw
    Write-Host "Updated ToolPaths.json contents"
    Write-Host $finaltoolPathsContents
}
catch {
    Write-Host "Error writing to file: $_"
    exit 1
}