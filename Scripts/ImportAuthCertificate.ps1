# Note: This script requires the Az module which can be installed on a dev machine with 'install-module Az'.
# If you are running on a SAW, you must run the Install-AzModuleOnSaw.ps1 script at the beginning of each session.

$vaultName = 'es-dev-staging-auth'
$secretName = 'SignCertInstaller-IntegrationTests-SSL'

Write-Host [QUERY] for secret with Name $secretName in Vault $vaultName 
$cert = Get-AzKeyVaultCertificate -VaultName $vaultName -Name $secretName
Write-Host Cert Name: $cert.Name
Write-Host Cert Version: $cert.Version
Write-Host Cert Enabled: $cert.Enabled
Write-Host Cert Expires: $cert.Expires
Write-Host Cert Thumbprint: $cert.Certificate.Thumbprint

Write-Host [VERIFY] if certificate already installed
$certificateLocation = "cert:\CurrentUser\My"
$installedCertificate = Get-ChildItem -Path $certificateLocation | Where-Object {$_.Thumbprint -eq $cert.Certificate.Thumbprint}
# For testing
# $installedCertificate| Remove-Item -Recurse
if ($installedCertificate.Thumbprint -eq $cert.Certificate.Thumbprint)
{
  Write-Host Certificate with Thumbprint $installedCertificate.Thumbprint already installed... Exiting.
  Exit 0
}

Write-Host [FETCH] certificate from keyvault
$secret = Get-AzKeyVaultSecret -VaultName $vaultName -Name $cert.Name -AsPlainText -ErrorAction Stop
$secretHasValue = -not [string]::IsNullOrWhiteSpace($secret)
Write-Host Cert Secret HasValue: $secretHasValue

Write-Host [EXPORT] certificate
$secretByte = [Convert]::FromBase64String($secret)
$x509Cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($secretByte, "", "Exportable,PersistKeySet")
$type = [System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx
$pfxFileBytes = $x509Cert.Export($type, $password)

Write-Host [SAVE] certificate
$certificateDestinationName = $vaultName + '-' + $secretName +'.pfx'
$certificateDesintationDirectory = [IO.Path]::Combine($env:TEMP, "CertificatesToImport");
$certificateDestinationPath = [IO.Path]::Combine($certificateDesintationDirectory, $certificateDestinationName)
Write-Host Saving cert to: $certificateDestinationPath
[System.IO.Directory]::CreateDirectory($certificateDesintationDirectory)
[System.IO.File]::WriteAllBytes($certificateDestinationPath, $pfxFileBytes)

Write-Host [IMPORT] certificate $certificateDestinationPath to cert store $certificateLocation
Import-PfxCertificate -FilePath $certificateDestinationPath -CertStoreLocation $certificateLocation