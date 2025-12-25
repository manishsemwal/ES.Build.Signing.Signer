<# 
.DESCRIPTION 
This script is used to read .cer files from a directory, import them to local certificate store, 
export to pfx file, and finally, tag and upload to a keyvault

.EXAMPLE
.\UpdateTestCertificates.ps1 -CertificatesDirectory D:\certificateRotation_0223\CER-Files -OutputDirectoryPath D:\certificateRotation_0223\Output

You will be prompted for password to secure the certificate files on disk

Note: This script requires the Az module which can be installed on a dev machine with 'install-module Az'.
If you are running on a SAW, you must run the Install-AzModuleOnSaw.ps1 script at the beginning of each session.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$true, HelpMessage="The directory path containing the .cer files to install.")]
    [string]$CertificatesDirectory,
    
    [Parameter(Mandatory=$true, HelpMessage="The output directory path used to stage the PFX files.")]
    [string]$OutputDirectoryPath,
       
    [Parameter(Mandatory=$false, HelpMessage="Optional: The name of the Azure Key Vault to import certificates to, defaults to es-ic-ingestion.")]
    [string]$KeyVaultName = "es-ic-ingestion",

    [Parameter(Mandatory=$True, HelpMessage="The password to secure the downloaded certificate files on disk.")]
    [SecureString]$PfxPassword
)

$ErrorActionPreference = "Stop"
$storePath = "Cert:\CurrentUser\My"

Write-Host "`nStarting certificate installation process..." -ForegroundColor Cyan
Write-Host "  CertificatesDirectory: $CertificatesDirectory" -ForegroundColor Gray
Write-Host "  KeyVaultName: $KeyVaultName" -ForegroundColor Gray
Write-Host "  OutputDirectoryPath: $OutputDirectoryPath" -ForegroundColor Gray
Write-Host "  StorePath: $storePath" -ForegroundColor Gray
Write-Host "`n"

# Validate certificates directory exists
if (-not (Test-Path $CertificatesDirectory -PathType Container)) {
    Write-Error "🛑 The specified certificate directory '$CertificatesDirectory' does not exist. Please specify a valid certificate directory path."
    exit 123 # The filename, directory name, or volume label syntax is incorrect.
}

if ($CertificatesDirectory -ieq $OutputDirectoryPath) {
    Write-Error "🛑 CertificatesDirectory cannot be the same as OutputDirectoryPath"
    exit 123 # The filename, directory name, or volume label syntax is incorrect.
}

# Create the output directory
if (-not (Test-Path $OutputDirectoryPath -PathType Container)) {
    New-Item -ItemType Directory -Path $OutputDirectoryPath | Out-Null
}

Write-Host "🔐 Verifying keyvault access"
try {
    Get-AzKeyVault -VaultName $KeyVaultName -ErrorAction Stop
    Write-Host "✅ Access to KeyVault '$KeyVaultName' is validated." -ForegroundColor Green
}
catch {
    Write-Error "🛑 Failed to validate access to KeyVault '$KeyVaultName': $($_.Exception.Message)"
    Write-Error "🛑 You may need to execute 'Install-Module Az.KeyVault -Scope CurrentUser -Force -AllowClobber'"
    exit 65
}

$certFileExtension = "*.cer"
$certFiles = Get-ChildItem -Path $CertificatesDirectory -Filter $certFileExtension -File
Write-Host "`nPROCESSING... $($certFiles.Count) '$certFileExtension' files in directory '$CertificatesDirectory'" -ForegroundColor Cyan
for ($i = 0; $i -lt $certFiles.Length; ++$i) {
    $currentCertFileIndex = "[{0}/{1}]" -f ($i+1), $certFiles.Length
    $certFile = $certFiles[$i]
    $certFilePath = $certFile.FullName
    $certFileName = $certFile.Name
    Write-Host "`n🔐 $currentCertFileIndex Installing '$certFileName' certificate from '$certFilePath'..."
    try {
        $cert = Import-Certificate -FilePath $certFilePath -CertStoreLocation $storePath
        $certThumbprint = $cert.Thumbprint
        Write-Host "✅ Certificate '$certFileName' successfully imported with thumbprint '$certThumbprint'." -ForegroundColor Green
    }
    catch {
        Write-Error "🛑 Failed to install certificate '$certFilePath' to store '$storePath'. Error: $_"
        exit 1601 # Installation failed due to an unspecified error.
    }
    
    $pfxFilePath = Join-Path $OutputDirectoryPath "$($certFile.BaseName).pfx"
    Write-Host "🔐 Exporting '$certFileName' certificate to '$pfxFilePath'..."
    try {
        Export-PfxCertificate -Cert "$storePath\$certThumbprint" `
            -FilePath $pfxFilePath `
            -Password $PfxPassword -Force
        Write-Host "✅ '$certFileName' certificate successfully exported to '$pfxFilePath'." -ForegroundColor Green
    }
    catch {
        Write-Error "🛑 Failed to export '$certFileName' certificate to '$pfxFilePath'. Error: $_"
        exit 82 # The directory or file cannot be created.
    }

    # 3rdParty_CR-TFU8YJ83.cer
    # Trim off the underscore and after for the name
    # So '3rdParty_CR-TFU8YJ83.cer' has a formatted name of '3rdParty'
    $formattedCertificateName = $certFileName -replace '_.*$'
   
    Write-Host "Add tags to certificate." -ForegroundColor Gray
    $Tags = @{
        "CertificateType" = "Leaf"
    }

    # Special case where this certificate needs to be marked exportable
    if($formattedCertificateName -ieq "OpcVsixSha2") {    
        $Tags.Add("Exportable", "True")
    }

    $Tags.GetEnumerator() | Foreach-Object { '  {0}={1}' -f $_.Key, $_.Value } | Out-String | Write-Host -ForegroundColor Gray

    Write-Host "🔐 Importing '$formattedCertificateName' certificate to '$KeyVaultName'"
    try {   
        Import-AzKeyVaultCertificate -VaultName $KeyVaultName -Name $formattedCertificateName -FilePath $pfxFilePath -Password $PfxPassword -Tag $Tags
        Write-Host "✅ $currentCertFileIndex '$formattedCertificateName' certificate successfully imported into '$KeyVaultName'." -ForegroundColor Green

        # if the cert is named Wscvsha2 also upload as DrtmEcc
        # this cert just needs to be in there twice for historic reasons...
        if($formattedCertificateName -ieq "Wscvsha2") {    
            Import-AzKeyVaultCertificate -VaultName $KeyVaultName -Name "DrtmEcc" -FilePath $pfxFilePath -Password $PfxPassword -Tag $Tags
            Write-Host "✅ $currentCertFileIndex 'DrtmEcc' certificate successfully imported into '$KeyVaultName'." -ForegroundColor Green
        }         
    }
    catch {
        Write-Error "🛑 Failed to import '$formattedCertificateName' certificate to '$KeyVaultName'. Error: $_"
        exit 58 # The specified server cannot perform the requested operation.
    }

} # foreach cert file

Write-Host "✅ All certificates installed and updated successfully." -ForegroundColor Green
