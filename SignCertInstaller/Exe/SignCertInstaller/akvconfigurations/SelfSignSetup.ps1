<# 
.DESCRIPTION 
This script is used to configure an IC Razzle environment to use the self signed test certificates scenario.
Razzle must be restarted after running this script.

.EXAMPLE
.\SelfSignSetup.ps1				  // Use this to setup razzle to use the self-signed scenario
.\SelfSignSetup.ps1 -action reset // Use this to revert SCI scenario config to default and delete leaf certs
#>

param (
	[switch]$reset
)

if (-not $reset) {
	# Step 1: Clean out existing test certificates using the command in an elevated session
	$certificates = Get-ChildItem -Path Cert:\\CurrentUser\\My | Where-Object { ($_.FriendlyName -like "*-MSFT") -and ($_.IssuerName.Name -like "*test*") }
	foreach ($cert in $certificates) {
		Remove-Item -Path ("Cert:\\CurrentUser\\My\\" + $cert.Thumbprint)
	}

	# Step 2: Navigate to %INIT% and create build-user.config if not already present
	$initPath = "$env:INIT"
	if (-not (Test-Path $initPath)) {
		Write-Error "INIT environment variable is not set."
		exit 1
	}

	$buildUserConfigPath = Join-Path $initPath "build-user.config"
	if (-not (Test-Path $buildUserConfigPath)) {
		New-Item -Path $buildUserConfigPath -ItemType File
	}

	# Step 3: Include or replace the line in the build-user.config file
	$lineToAdd = "signing.policy.akvconfiguration=%SIGNCERTINSTALLER_KEYSETDIR%\WindowsEsTest-Self-Signed.json"
	$configContent = Get-Content -Path $buildUserConfigPath

	if ($configContent -match "signing.policy.akvconfiguration=") {
		# Replace existing entry
		$configContent = $configContent -replace "signing.policy.akvconfiguration=.*", $lineToAdd
		Set-Content -Path $buildUserConfigPath -Value $configContent
	} else {
		 # Add new entry
		Add-Content -Path $buildUserConfigPath -Value $lineToAdd
	}
}
else {
	# Step 1: Remove the self-signed config from the build-user.config file
	$initPath = "$env:INIT"
	if (-not (Test-Path $initPath)) {
		Write-Error "INIT environment variable is not set."
		exit 1
	}

	$buildUserConfigPath = Join-Path $initPath "build-user.config"
	if (Test-Path $buildUserConfigPath) {
		$configContent = Get-Content -Path $buildUserConfigPath
		$configContent = $configContent -replace "signing.policy.akvconfiguration=.*", ""
		Set-Content -Path $buildUserConfigPath -Value $configContent
	}

	# Step 2: Delete all certificates in the user certificate personal store with a friendlyname that ends with "SelfSigned"
	$certificates = Get-ChildItem -Path Cert:\\CurrentUser\\My | Where-Object { ($_.FriendlyName -like "*-SelfSigned") -and ($_.IssuerName.Name -like "*test*") }
	foreach ($cert in $certificates) {
		Remove-Item -Path ("Cert:\\CurrentUser\\My\\" + $cert.Thumbprint)
	}
}

# Delete thumbprint cache
$machinedataPath = "$env:OSBuildToolsRoot\\.machinedata"
if (Test-Path $machinedataPath) {
	Remove-Item -Path ($machinedataPath) -Recurse
}

Write-Output "Certificate configuration complete. Please restart razzle."