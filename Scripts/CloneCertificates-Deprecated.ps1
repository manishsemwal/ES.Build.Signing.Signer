<# 

.DESCRIPTION 
This script is used to clone certificates between keyvaults

.EXAMPLE
.\CloneCertificates.ps1 -Action Download -OutputDirectoryPath "D:\temp\certificates" -CertificateNameFilter "Kit" -SourceKeyVault "es-ic-ingestion"
.\CloneCertificates.ps1 -Action Clone -OutputDirectoryPath "D:\temp\certificates" -CertificateNameFilter "Kit" -SourceKeyVault "es-ic-ingest" -DestinationKeyVault "es-dev-stage" 
.\CloneCertificates.ps1 -Action Clone -OutputDirectoryPath "D:\temp\certificates" -CertificateNameFilter "*" -SourceKeyVault "es-ic-ingest" -DestinationKeyVault "es-dev-stage" -OverwriteTags

You will be prompted for password to secure the downloaded files on disk and/or use the downloaded files for upload

Note: This script requires the Az module which can be installed on a dev machine with 'install-module Az'.
If you are running on a SAW, you must run the Install-AzModuleOnSaw.ps1 script at the beginning of each session.
#>

[CmdletBinding()]
param(
    [ValidateSet('Download', 'Upload', 'Clone')]
    [Parameter(Mandatory=$True, HelpMessage="The action to perform: 'Upload', 'Download', or 'Clone' (which does both Upload and Download).")]
    [string]$Action,
    
    [Parameter(Mandatory=$False, HelpMessage="Optional: The subject or issuer name filter for certificates to download, defaults to no filter.")]
    [string]$CertificateNameFilter = "*",
    
    [Parameter(Mandatory=$False, HelpMessage="The name of the key vault to copy to (for upload action only).")]
    [string]$DestinationKeyVault,

    [Parameter(Mandatory=$True, HelpMessage="The output directory where the PFX file will be saved, along with any tags and metadata.")]
    [string]$OutputDirectoryPath,

    [Parameter(HelpMessage="Optional: Specifies whether to overwrite tags when uploading certificates. By default, tags will be merged between the source and destination certificate(s)")]
    [switch]$OverwriteTags,

    [Parameter(Mandatory=$True, HelpMessage="The password to secure the downloaded certificate files on disk.")]
    [SecureString]$Password,
    
    [Parameter(Mandatory=$False, HelpMessage="The name of the key vault to copy from (for download action only).")]
    [string]$SourceKeyVault
)

Set-StrictMode -Version 2
$ErrorActionPreference = "Stop"

$cerExtension = ".cer"
$pfxExtension = ".pfx"
$txtExtension = ".txt"

Write-Host "`nStarting clone certificates process..." -ForegroundColor Cyan
Write-Host " Action: $Action"
Write-Host " CertificateNameFilter: $CertificateNameFilter"
Write-Host " DestinationKeyVault: $DestinationKeyVault"
Write-Host " OverwriteTags: $OverwriteTags"
Write-Host " OutputDirectoryPath: $OutputDirectoryPath"
Write-Host " Password: $Password"
Write-Host " SourceKeyVault: $SourceKeyVault"
Write-Host "`n"

if ($SourceKeyVault -eq $DestinationKeyVault) {
    Write-Error "Source and destination keyvaults cannot be the same and/or you did not specify one."
    exit 160 # ERROR_BAD_ARGUMENTS
}

if ($Action -ieq "Upload") {
    if (-not $DestinationKeyVault) {
        Write-Error "Error: The DestinationKeyVault parameter is required when the action is 'Upload'."
        exit 160 # ERROR_BAD_ARGUMENTS
    }
} elseif ($Action -ieq "Download") {
    if (-not $SourceKeyVault) {
        Write-Error "Error: The SourceKeyVault parameter is required when the action is 'Download'."
        exit 160 # ERROR_BAD_ARGUMENTS
    }
} elseif ($Action -ieq "Clone") {
    if (-not $SourceKeyVault -or -not $DestinationKeyVault) {
        Write-Error "Error: Both SourceKeyVault and DestinationKeyVault parameters are required when the action is 'Clone'."
        exit 160 # ERROR_BAD_ARGUMENTS
    }
}

if (-not (Test-Path -Path $OutputDirectoryPath)) {
    Write-Host "Creating output directory $OutputDirectoryPath"
    New-Item -ItemType Directory -Path $OutputDirectoryPath
}

<#

.DESCRIPTION
This function downloads a certificate from the specified Key Vault to a .cer or .pfx file

.EXAMPLE
$certBytes = DownloadCertificate -vault "MyVault" -name "MyCertificate" -outputDirectoryPath "d:\temp\certificates"

#>
function DownloadCertificate {
    param (
        [Parameter(Mandatory=$true, HelpMessage="The name of the certificate to download.")]
        [string]$name,

        [Parameter(Mandatory=$true, HelpMessage="The path of the directory where the certificate file will be saved.")]
        [string]$outputDirectoryPath,
    
        [Parameter(Mandatory=$true, HelpMessage="The name of the Key Vault where the certificate is stored.")]
        [string]$vault
    )

    $SecretText = Get-AzKeyVaultSecret -VaultName $vault -Name $name -AsPlainText
    $SecretBytes = [Convert]::FromBase64String($SecretText)

    $Cert = Get-AzKeyVaultCertificate -VaultName $vault -Name $name

    $SecretText | Add-Content -Path (Join-Path -Path $outputDirectoryPath -ChildPath "$name.secret.txt")
    if ($null -ne $Cert) {
        $Cert | Add-Content -Path (Join-Path -Path $outputDirectoryPath -ChildPath "$name.iscert.txt")
    }

    $X509Certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($SecretBytes, "", "Exportable,PersistKeySet")
    if ($X509Certificate.HasPrivateKey) {
        $pfxPath = Join-Path -Path $outputDirectoryPath -ChildPath "$name$pfxExtension"
        Export-PfxCertificate -Cert $X509Certificate -FilePath $pfxPath -Password $Password | Out-Null
    } else {
        $cerPath = Join-Path -Path $outputDirectoryPath -ChildPath "$name$cerExtension"
        Export-Certificate -Cert $X509Certificate -FilePath $cerPath | Out-Null
    } 
}

<#

.DESCRIPTION
The MergeCertificateTags function takes two sets of tags, flattens them, and merges them into a single hashtable. 
If a key exists in both sets, the value from the source set will overwrite the value from the destination set.

.EXAMPLE
MergeCertificateTags -sourceTags $sourceTagsHashTable -destinationTags $destinationTagsHashTable

#>
function MergeCertificateTags {
    param (
        [Parameter(Mandatory=$true, HelpMessage="An array of hashtables containing the source tags.")]
        [AllowNull()]
        [Hashtable[]]$sourceTags,

        [Parameter(Mandatory=$true, HelpMessage="An array of hashtables containing the destination tags.")]
        [AllowNull()]
        [Hashtable[]]$destinationTags
    )

    if ($null -eq $sourceTags) {
        return $destinationTags
    }

    if ($null -eq $destinationTags) {
        return $sourceTags
    }

    $out = @{}

    foreach ($key in $destinationTags.Keys) {
        $out.$Key = $destinationTags.$Key
    }

    foreach ($key in $sourceTags.Keys) {
        $out.$key = $sourceTags.$key
    }

    if ($out -and ($out.Count -gt 0)){
       return $out
    }

    return $null
}


if (($Action -ieq "Download") -or ($Action -ieq "Clone")) {
    Write-Host "Attempting to download certificates from $SourceKeyVault with filter '$certificateNameFilter'" -ForegroundColor Cyan

    Write-Host "Clean output directory before download" -ForegroundColor Gray
    if (Test-Path -Path $OutputDirectoryPath) {
        Get-ChildItem -Path $OutputDirectoryPath -File -Recurse | Remove-Item -Force
    } 

    Write-Host "Enumerate keyvault secrets" -ForegroundColor Gray
    $sourceKeyVaultSecrets = Get-AzKeyVaultSecret -VaultName $SourceKeyVault | 
        Where-Object { $_.Name -like "*$certificateNameFilter*" } |
        Sort-Object -Property Name
    
    foreach ($sourceKeyVaultSecret in $sourceKeyVaultSecrets) {
        
        $name = $sourceKeyVaultSecret.Name   
        Write-Host " [Download] $name" -ForegroundColor Gray

        $tagsFilePath = "$OutputDirectoryPath\$name.tags$txtExtension"  
        if (Test-Path -Path $tagsFilePath) {
            Remove-Item -Path $tagsFilePath -Force
        }

        if ($null -ne $sourceKeyVaultSecret.Tags) {
            $sourceKeyVaultSecret.Tags.GetEnumerator() | ForEach-Object {
                Write-Host "Add tags from txt" -ForegroundColor Gray
                Add-Content -Path $tagsFilePath -Value "$($_.Key)=$($_.Value)"
            }
        }

        Write-Host "Add contentTypes data" -ForegroundColor Gray
        $contentTypePath = Join-Path $OutputDirectoryPath -ChildPath "$name.contenttype$txtExtension"
        if (Test-Path -Path $contentTypePath) {
            Remove-Item -Path $contentTypePath -Force
        }
        $sourceKeyVaultSecret.ContentType | Add-Content $contentTypePath

        Write-Host "Add expires data" -ForegroundColor Gray
        $expiresPath = Join-Path $OutputDirectoryPath -ChildPath "$name.expires$txtExtension"
        if (Test-Path -Path $expiresPath) {
            Remove-Item -Path $expiresPath -Force
        }
        $sourceKeyVaultSecret.Expires | Add-Content $expiresPath

        Write-Host "Downloading certificate $name from $SourceKeyVault" -ForegroundColor Gray
        DownloadCertificate -vault $SourceKeyVault -name $name -outputDirectoryPath $OutputDirectoryPath
        Write-Host "Downloaded $name from $SourceKeyVault" -ForegroundColor Gray
    }
}

if (($Action -ieq "Upload") -or ($Action -ieq "Clone")) {
    $certificatesFromFile = @(Get-ChildItem -Path $OutputDirectoryPath -Recurse -Include *$pfxExtension, *$cerExtension)
    Write-Host "Attempting to import $($certificatesFromFile.Count) certificates to $DestinationKeyVault key vault" -ForegroundColor Cyan
    
    for ($i = 0; $i -lt $certificatesFromFile.Count; ++$i) {
        $certificateFromFile = $certificatesFromFile[$i]
        $certificateName = $certificateFromFile.BaseName
        Write-Host " [Upload] [$($i + 1)/$($certificatesFromFile.Count)] certificate: $certificateName" -ForegroundColor Gray   
   
        # Add Tags
        $sourceTags = @()
        $tagsTxtPath = Join-Path -Path $OutputDirectoryPath -ChildPath "$certificateName.tags$txtExtension"
        if (Test-Path -Path $tagsTxtPath) {
            $content = Get-Content -Path $tagsTxtPath -Raw
            $sourceTags = $content | ConvertFrom-StringData
        }

        if ($null -ne $sourceTags) {
            Write-Host "  sourceTags: $(($sourceTags.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')" -ForegroundColor Gray 
        }

        $destinationTags = $null
        if ($false -eq $OverwriteTags) {
            $destinationKeyVaultSecret = Get-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name $certificateName
            if ($null -ne $destinationKeyVaultSecret) {
                if ($null -ne $destinationKeyVaultSecret.Tags) {
                    $destinationTags = $destinationKeyVaultSecret.Tags
                    Write-Host "  destinationTags: $(($destinationTags.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')" -ForegroundColor Gray 
                }
            } 
        }
        
        $mergedTags = MergeCertificateTags -sourceTags $sourceTags -destinationTags $destinationTags
        
        if ($null -ne $mergedTags) {
            Write-Host "  tags: $(($mergedTags.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')" -ForegroundColor Gray 
        } 

        $isCertTxtPath = Join-Path -Path $OutputDirectoryPath -ChildPath "$certificateName.iscert$txtExtension"
        if (Test-Path $isCertTxtPath) {
            Import-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name $certificateName -FilePath $certificateFromFile.FullName -Password $Password -Tag $mergedTags | Out-Null
        } else {
            $contentTypePath = Join-Path -Path $OutputDirectoryPath -ChildPath "$certificateName.contenttype$txtExtension"
            $expiresPath = Join-Path -Path $OutputDirectoryPath -ChildPath "$certificateName.expires$txtExtension"
            $secretTextPath = Join-Path -Path $OutputDirectoryPath -ChildPath "$certificateName.secret$txtExtension"
            
            $contentType = Get-Content -Path $contentTypePath -Raw
            $expires = Get-Content -Path $expiresPath -Raw
            $secretText = Get-Content -Path $secretTextPath -Raw
            
            # The following line will cause OB pipelines to fail. TODO: Should be addressed with a future task:
            # https://dev.azure.com/microsoft/OS/_sprints/taskboard/Tool%20Benders/OS/2411?workitem=54794968
            #$Secure_secretText = ConvertTo-SecureString $secretText -AsPlainText -Force
            #Set-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name $certificateName -SecretValue $Secure_secretText -Tag $mergedTags -Expires $expires -ContentType $contentType | Out-Null
        }
    }    
} # if action is upload

