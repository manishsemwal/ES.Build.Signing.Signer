$PrincipalNameCache = @{}
$PrincipalNameCacheFile = ".\PrincipalNameCache.json"

function Restore-Cache($cacheFile) {
    if (-not $script:PrincipalNameCache) {
        $script:PrincipalNameCache = @{}
    }
    if (Test-Path $cacheFile) {
        Write-Host "Loading cache from $cacheFile"
        $jsonObj = Get-Content $cacheFile | ConvertFrom-Json
        # Convert PSCustomObject to Hashtable
        $script:PrincipalNameCache = @{}
        foreach ($p in $jsonObj.PSObject.Properties) {
            $script:PrincipalNameCache[$p.Name] = $p.Value
        }
    }
    else {
        Write-Host "No cache found at $cacheFile"
    }
}

function Save-Cache($cacheFile) {
    if ($script:PrincipalNameCache) {
        Write-Host "Saving cache to $cacheFile"
        $script:PrincipalNameCache | ConvertTo-Json | Set-Content $cacheFile
    }    
}

function Resolve-PrincipalName($input, $principalId) {
    # Use the global cache

    # Use or create global cache
    if (-not $script:PrincipalNameCache) {
        $script:PrincipalNameCache = @{}
    }

    $guid = Extract-Guid $input
    if (-not $guid) {
        if ($principalId -match '^[0-9a-fA-F-]{36}$') {
            $guid = $principalId
        }
        else {
            return $input
        }
    }

    # Return from cache if available
    if ($script:PrincipalNameCache.ContainsKey($guid)) {
        return $script:PrincipalNameCache[$guid]
    }

    # Try user
    try {
        $user = az ad user show --id $guid -o json 2>$null | ConvertFrom-Json
        if ($user -and $user.displayName) {
            $script:PrincipalNameCache[$guid] = $user.displayName
            return $user.displayName
        }
    }
    catch {}

    # Try group
    try {
        $group = az ad group show --group $guid -o json 2>$null | ConvertFrom-Json
        if ($group -and $group.displayName) {
            $script:PrincipalNameCache[$guid] = $group.displayName
            return $group.displayName
        }
    }
    catch {}

    # Try service principal
    try {
        $sp = az ad sp show --id $guid -o json 2>$null | ConvertFrom-Json
        if ($sp -and $sp.displayName) {
            $script:PrincipalNameCache[$guid] = $sp.displayName
            return $sp.displayName
        }
    }
    catch {}

    # Not found, cache original string
    $script:PrincipalNameCache[$guid] = $input
    return $input
}
function Extract-Guid($input) {
    # Find the first GUID in the string (case-insensitive)
    $guidPattern = '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}'
    if ($input -match $guidPattern) {
        return $Matches[0]
    }
    return $null
}

function Write-RBACAssignments($KeyVaultName, $ResourceGroupName, $SubscriptionId, $OutputPath) {
    # # Set these variables
    # $KeyVaultName = "es-ic-kv1"
    # $ResourceGroupName = "keyvault-ic-westus3"
    # $SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"

    Write-Host "Getting RBAC assignments for Key Vault $KeyVaultName in Resource Group $ResourceGroupName in Subscription $SubscriptionId"

    # Get the Key Vault resource ID
    $kvResourceId = az keyvault show --name $KeyVaultName --resource-group $ResourceGroupName --subscription $SubscriptionId --query id -o tsv

    # Define scopes
    $resourceGroupScope = "/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroupName"
    $subscriptionScope = "/subscriptions/$SubscriptionId"

    # Query role assignments at each scope
    $kvAssignments = @(az role assignment list --scope $kvResourceId --subscription $SubscriptionId -o json | ConvertFrom-Json)
    $rgAssignments = @(az role assignment list --scope $resourceGroupScope --subscription $SubscriptionId -o json | ConvertFrom-Json)
    $subAssignments = @(az role assignment list --scope $subscriptionScope --subscription $SubscriptionId -o json | ConvertFrom-Json)

    # Add inheritance info
    foreach ($a in $kvAssignments)   { $a | Add-Member -NotePropertyName InheritedFrom -NotePropertyValue "KeyVault" }
    foreach ($a in $rgAssignments)   { $a | Add-Member -NotePropertyName InheritedFrom -NotePropertyValue "ResourceGroup" }
    foreach ($a in $subAssignments)  { $a | Add-Member -NotePropertyName InheritedFrom -NotePropertyValue "Subscription" }

    # Combine all assignments
    $allAssignments = @($kvAssignments + $rgAssignments + $subAssignments)

    # Resolve principal names
    foreach ($a in $allAssignments) {
        $a | Add-Member -NotePropertyName ResolvedPrincipalName -NotePropertyValue (Resolve-PrincipalName $a.principalName $a.principalId)
    }

    # Add header to log
    "RBAC assignments for Key Vault $KeyVaultName in Resource Group $ResourceGroupName in Subscription $SubscriptionId" | Add-Content -Path $OutputPath
    "=====================================================================================================" | Add-Content -Path $OutputPath

    # Write roles to log
    $allAssignments 
    | Sort-Object RoleDefinitionName, ResolvedPrincipalName, InheritedFrom 
    | Select-Object `
        @{Name="PrincipalName";Expression={ $_.ResolvedPrincipalName }},
        @{Name="Role";Expression={ $_.roleDefinitionName }},
        InheritedFrom,
        @{Name="Scope";Expression={ $_.scope }}`
    | Format-Table | Out-String | Add-Content -Path $OutputPath
}


# Set these variables
#$KeyVaultName = "es-ic-kv1"
#$ResourceGroupName = "keyvault-ic-westus3"
$SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
$OutputPath = "keyvault-rbac.log"

Restore-Cache $PrincipalNameCacheFile

# Get all Key Vaults in the subscription
$keyVaults = az keyvault list --subscription $SubscriptionId -o json | ConvertFrom-Json

foreach ($kv in $keyVaults | Sort-Object name) {
    $KeyVaultName = $kv.name
    $ResourceGroupName = $kv.resourceGroup
    Write-RBACAssignments $KeyVaultName $ResourceGroupName $SubscriptionId $OutputPath
}

Save-Cache $PrincipalNameCacheFile