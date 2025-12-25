<# 
.DESCRIPTION 
This script is used to add permissions to keyvaults

.EXAMPLE
.\UpdateAccessPolicies.ps1 -KeyVaultNames "KeyVault1","KeyVault2" -ApplicationId "424242424242-8293-4ea0-9cde-e1276ce424242"
.\UpdateAccessPolicies.ps1 -TagName "UseCase" -TagValue "Staging" -ApplicationId "424242424242-8293-4ea0-9cde-e1276ce424242"
.\UpdateAccessPolicies.ps1 -Permissions "Get","List" -KeyVaultNames "KeyVault1","KeyVault2" -ApplicationId "424242424242-8293-4ea0-9cde-e1276ce424242"

Note: This script requires the Az module which can be installed on a dev machine with 'install-module Az'.
If you are running on a SAW, you must run the Install-AzModuleOnSaw.ps1 script at the beginning of each session.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false, HelpMessage="Optional: The KeyVault access policies to grant... Defaults to Get,List")]
    [ValidateSet('Get', 'List', 'Delete', 'Purge', 'Recover', 'Restore', 'Set', 'Update', 'Backup', 'Create', 'Import', 'Manage', 'Recover', 'Restore', 'UnwrapKey', 'WrapKey')]
    [string[]]$AccessPolicies = @('Get', 'List'),

    [Parameter(Mandatory=$true, HelpMessage="The ApplicationId to grant permissions to")]
    [string]$ApplicationId,

    [Parameter(Mandatory=$false, HelpMessage="Optional: The KeyVault names to update access policy in, alternatively, use tags")]
    [string[]]$KeyVaultNames,

    [Parameter(Mandatory=$false, HelpMessage="Optional: The KeyVault tag filter name to update access policy in, alternatively, use KeyVaultNames")]
    [string]$TagName,

    [Parameter(Mandatory=$false, HelpMessage="Optional: The KeyVault tag filter value to update access policy in, alternatively, use KeyVaultNames")]
    [string]$TagValue
)

$ErrorActionPreference = "Stop"

Write-Host "`nStarting UpdateAccessPolicies:"
Write-Host "  ApplicationId: $ApplicationId" -ForegroundColor Gray
Write-Host "  KeyVaultNames: $KeyVaultNames" -ForegroundColor Gray
Write-Host "  AccessPolicies: $AccessPolicies" -ForegroundColor Gray
Write-Host "  TagName: $TagName" -ForegroundColor Gray
Write-Host "  TagValue: $TagValue" -ForegroundColor Gray
Write-Host "`n"

Write-Host "Get the service principal for ApplicationId '$ApplicationId'"
$servicePrincipal = $null
try {
    $servicePrincipal = Get-AzADServicePrincipal -ApplicationId $ApplicationId
    Write-Host "Service principal for $ApplicationId found [$($servicePrincipal.Id)] '$($servicePrincipal.DisplayName)'" -ForegroundColor Green
}
catch {
    Write-Error "Failed to get service principal for '$ApplicationId'`nYou may need to execute 'Install-Module Az.Resources -Scope CurrentUser -Force -AllowClobber'`n$($_.Exception.Message)"
    exit 65 # ERROR_NETWORK_ACCESS_DENIED
}

if ($null -eq $servicePrincipal) {
    Write-Error "Failed to get service principal for '$ApplicationId'. Check you have the correct ApplicationId"
    exit 160 # ERROR_BAD_ARGUMENTS
}

# Check if TagName and TagValue are specified to filter Key Vaults by tag
if ($TagName -and $TagValue) {
    # Log a message that the script is getting the Key Vaults by tag
    Write-Host "Getting Key Vaults by tag." -ForegroundColor Gray

    # Get the Key Vaults with the specified tag
    $KeyVaultNames = Get-AzKeyVault -Tag @{ $TagName = $TagValue } | Select-Object -ExpandProperty VaultName

    if ($null -eq $KeyVaultNames) {
        Write-Error "No key vaults were found with the specified tag Name='$TagName' Value=$TagValue'"
        exit 160 # ERROR_BAD_ARGUMENTS
    }
}
# Check if KeyVaultNames are specified to get the Key Vaults by name
elseif ($KeyVaultNames) {
    # Log a message that the script is getting the Key Vaults by name
    Write-Host "Getting Key Vaults by name." -ForegroundColor Gray
}
else {
    # Log a message that neither TagName and TagValue nor KeyVaultNames are specified
    Write-Error "Neither TagName and TagValue nor KeyVaultNames are specified. Please specify at least one of them."
    exit 160 # ERROR_BAD_ARGUMENTS
}

if ($null -eq $KeyVaultNames) {
    Write-Error "Neither Tag or KeyVaultNames were found. Please specify at least one of them with the correct values."
    exit 160 # ERROR_BAD_ARGUMENTS
}

Write-Host "Adding access policies to $($KeyVaultNames.Count) keyvaults" -ForegroundColor Cyan
foreach ($KeyVaultName in $KeyVaultNames) {
    Write-Host "Verifying '$KeyVaultName' keyvault access"
    try {
        Get-AzKeyVault -VaultName $KeyVaultName | Select-Object Name, VaultUri, ResourceGroupName, Location, Sku
        Write-Host "Access to KeyVault '$KeyVaultName' is validated." -ForegroundColor Green
    }
    catch {
        Write-Error "Failed to validate access to KeyVault '$KeyVaultName'`nYou may need to execute 'Install-Module Az.KeyVault -Scope CurrentUser -Force -AllowClobber'`n$($_.Exception.Message)"
        exit 65 # ERROR_NETWORK_ACCESS_DENIED
    }   
    
    Write-Host "Create access policy with '$AccessPolicies' permissions for servicePrincipal '$($servicePrincipal.Id)' to '$KeyVaultName'"
    try {
        Set-AzKeyVaultAccessPolicy -VaultName $KeyVaultName -ObjectId $servicePrincipal.Id -PermissionsToSecrets $AccessPolicies -PermissionsToKeys $AccessPolicies -PermissionsToCertificates $AccessPolicies -BypassObjectIdValidation 
        (Get-AzKeyVault -VaultName $KeyVaultName).AccessPolicies | Where-Object {$_.ObjectId -eq $servicePrincipal.Id}
        Write-Host "Access policy '$AccessPolicies' added in '$KeyVaultName' for '$ApplicationId $($servicePrincipal.DisplayName)'" -ForegroundColor Green
    }
    catch {
        Write-Error "Failed to update access policy for '$ApplicationId' in '$KeyVaultName': $($_.Exception.Message)"
        exit 110 # ERROR_OPEN_FAILED
    }
}

Write-Host "COMPLETED updating access policies"
