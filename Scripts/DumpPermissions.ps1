<# 

.DESCRIPTION 
This script is used to dump the permission data from all keyvaults in the current subscription.
Use
Login-AzAccount # log into azure
Get-AzSubscription # shows the subscriptions
Select-AzSubscription -SubscriptionName "your sub name"

Note: This script requires the Az module which can be installed on a dev machine with 'install-module Az'.
If you are running on a SAW, you must run the Install-AzModuleOnSaw.ps1 script at the beginning of each session.
If you need PME data, you have to use a SAW.
If you're working on a SAW, please download the signed script from the CI pipeline.

.EXAMPLE
.\DumpPermissions.ps1 > outFileName.txt

#>

$keyVaultMetas = Get-AzKeyVault | Select-Object VaultName, ResourceGroupName, ResourceID, Location | Sort-Object VaultName
foreach($keyVaultMeta in $keyVaultMetas) {

	Write-Output "Vault: $($keyVaultMeta.VaultName)"
	Write-Output "ResourceGroup: $($keyVaultMeta.ResourceGroupName)"
	Write-Output "ResourceId: $($keyVaultMeta.ResourceID)"
	Write-Output "Location: $($keyVaultMeta.Location)"
	$keyVault = Get-AzKeyVault -VaultName $keyVaultMeta.VaultName
	
	Write-Output "  Access Policies:"
	$deleted = "==Deleted=="

	# save all the access policies with the computed information, so we can sort by display name
	$accessPolicies = @()
	foreach ($accessPolicy in $keyVault.AccessPolicies) {

		$principal = $null
		try {
			$principal = Get-AzADServicePrincipal -ObjectId $accessPolicy.ObjectId -ErrorAction SilentlyContinue
		}
		catch {}
		
		if ($null -eq $principal) { $displayName = $deleted } else { $displayName = $principal.DisplayName }
		if ($null -eq $principal) { $principalType = $deleted } else { $principalType = $principal.ServicePrincipalType }
	
		$accessPolicies += [PSCustomObject]@{
			DisplayName = $displayName
			ObjectId = $accessPolicy.ObjectId
			PermissionsToKeys = $accessPolicy.PermissionsToKeys
			PermissionsToSecrets = $accessPolicy.PermissionsToSecrets
			PermissionsToCertificates = $accessPolicy.PermissionsToCertificates
			PrincipalType = $principalType
		}
	}

	# sort and write out
	$sortedPolicies = $accessPolicies | Sort-Object DisplayName
	foreach($accessPolicy in $sortedPolicies) {
		Write-Output "    DisplayName: $($accessPolicy.DisplayName)"
		Write-Output "    ObjectId: $($accessPolicy.ObjectId)"
		Write-Output "    PermsKeys: $($accessPolicy.PermissionsToKeys)"
		Write-Output "    PermsSecrets: $($accessPolicy.PermissionsToSecrets)"
		Write-Output "    PermsCertificates: $($accessPolicy.PermissionsToCertificates)"
		Write-Output "    PrincipalType: $($accessPolicy.PrincipalType)"
		Write-Output ""
	}

	Write-Output ""
}