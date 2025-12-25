[CmdletBinding()]
param(
    [Parameter(Mandatory=$True)]
    [string]$SourceKeyVault,
    [Parameter(Mandatory=$True)]
    [string]$DestinationKeyVault,

    [Parameter(Mandatory=$False)]
    [string]$DestinationSuffix = $Null,
    [Parameter(Mandatory=$False)]
    [switch]$MergeTags = $False,
    [Parameter(Mandatory=$False)]
    [string]$CertificateNameFilter = $Null
)

Set-StrictMode -Version 2

function HashArrayToSortedString($hashArray) 
{
    if($null -eq $hashArray)
    {
        return ""
    }

    foreach($hashTable in $hashArray)
    {
        $keys = $hashTable.Keys | Sort-Object
        foreach($key in $keys)
        {
            $out += "$key : $($keys[$key])"
        }
    }

    return [string]::Join("`n", ($out | Sort-Object))
}

function HashArraysAreEqual($hashArray1, $hashArray2) 
{
    $str1 = HashArrayToSortedString $hashArray1
    $str2 = HashArrayToSortedString $hashArray2
    $str1 -eq $str2
}

function DownloadCertificate($vault, $name)
{
    #Retrieve secret and convert to byte array
    $SecretText = Get-AzKeyVaultSecret -VaultName $vault -Name $name -AsPlainText
    $Cert = Get-AzKeyVaultCertificate -VaultName $vault -Name $name
    $SecretBytes = [Convert]::FromBase64String($SecretText)

    #Import certificate byte array 
    $X509Certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($SecretBytes, "", "Exportable,PersistKeySet")

    #Add the certificate to a collection and store the collection to avoid writing the certificate out to file system.
    $X509CertificateCollection = New-Object System.Security.Cryptography.X509Certificates.X509CertificateCollection 

    $X509CertificateCollection.Add($X509Certificate) | Out-Null
    
    $IsCert = $null -ne $Cert
    
    # The following line will cause OB pipelines to fail. TODO: Should be addressed with a future task:
    # https://dev.azure.com/microsoft/OS/_sprints/taskboard/Tool%20Benders/OS/2411?workitem=54794968
    # $SecretText = ConvertTo-SecureString -String $SecretText -AsPlainText -Force

    $IsCert
    $X509CertificateCollection
    $SecretText
}

function FlattenTags($tags)
{
    $out = @{}
    foreach($hashTable in $tags)
    {
        foreach($kvp in $hashTable.GetEnumerator())
        {
            $out.Add($kvp.Name, $kvp.Value)
        }
    }

    $out
}

function MergeTags($sourceTags, $destinationTags)
{
    $flatSourceTags = FlattenTags $sourceTags
    $flatDestinationTags = FlattenTags $destinationTags

    $fs = $flatSourceTags | Out-String
    $ds = $flatDestinationTags | Out-String
    Write-Host "Source Tags: $fs"
    Write-Host "Dest Tags: $ds"

    $out = @{}

    foreach($key in $flatDestinationTags.Keys)
    {
        $out.$Key = $flatDestinationTags.$Key
    }

    foreach($key in $flatSourceTags.Keys)
    {
        $out.$key = $flatSourceTags.$key
    }

    $os = $out | Out-String
    Write-Host "Result Tags: $os"

    $out
}

Write-Host "Connecting to $SourceKeyVault"
$sourceMetadatas = Get-AzKeyVaultSecret -VaultName $SourceKeyVault
Write-Host "Connecting to $DestinationKeyVault"
$destMetadatas = Get-AzKeyVaultSecret -VaultName $DestinationKeyVault

foreach($sourceMetadata in $sourceMetadatas)
{
    $name = $sourceMetadata.Name
    Write-Host "Evaluating $name"

    if($CertificateNameFilter -ne $Null -and $CertificateNameFilter -ne "" -and $name -notlike $CertificateNameFilter)
    {
        Write-Host "$name doesn't match filter '$CertificateNameFilter', skipping"
        continue
    }

    $contentAction = "Skip"
    $metadataAction = ""

    $destMetadata = $destMetadatas | Where-Object {$_.Name -eq "$name$DestinationSuffix" } | Select-Object -First 1
    if (!$destMetadata) 
    {
        Write-Host "Destination does not contain $name$DestinationSuffix"
        $contentAction = "Create"
    }
    else
    {
        if (!(HashArraysAreEqual $sourceMetadata.Tags $destMetadata.Tags))
        {
            Write-Host "Tags differ for $name by key/value"
            $metadataAction += "tags "
        }
        if ($sourceMetadata.ContentType -ne $destMetadata.ContentType)
        {
            Write-Host "ContentType differs for $name"
            $metadataAction += "contenttype "
        }
        if ($sourceMetadata.Expires -ne $destMetadata.Expires)
        {
            Write-Host "Expiration differs for $name"
            $contentAction = "Update"
            $metadataAction += "expiration "
        }
    }

    Write-Host "Will take content action: $contentAction and metadata actions: [$metadataAction]"

    if($contentAction -eq "Create" -or $contentAction -eq "Update" -or $metadataAction -ne "")
    {
        $certData = DownloadCertificate $SourceKeyVault $name
        $isCert = $certData[0]
        $certCollection = $certData[1]
        $secretText = $certData[2]

        if($contentAction -eq "Create" -or $contentAction -eq "Update")
        {
            if ($isCert)
            {
                Import-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -CertificateCollection $certCollection -Tag $sourceMetadata.Tags | Out-Null
            }
            else
            {
                Set-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -SecretValue $secretText -Tag $sourceMetadata.Tags -Expires $sourceMetadata.Expires -ContentType $sourceMetadata.ContentType | Out-Null
            }

            $destMetadata = Get-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix"
            Write-Host "$($contentAction)d secret $name$DestinationSuffix in $DestinationKeyVault"
        }

        if($metadataAction -ne "")
        {
            if($metadataAction -like "*tags*")
            {
                $tagsToWrite = FlattenTags $sourceMetadata.Tags
                
                if($MergeTags)
                {
                    $tagsToWrite = MergeTags $sourceMetadata.Tags $destMetadata.Tags
                }

                if($isCert)
                {
                    Set-AzKeyVaultCertificateAttribute -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -Tag $tagsToWrite | Out-Null
                }
                else
                {
                    Update-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -Tag $tagsToWrite | Out-Null
                }
                Write-Host "Updated tags for secret $name$DestinationSuffix in $DestinationKeyVault"
            }

            if($metadataAction -like "*contenttype*")
            {
                Update-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -ContentType $sourceMetadata.ContentType | Out-Null
                Write-Host "Updated contenttype for secret $name$DestinationSuffix in $DestinationKeyVault"
            }

            if($metadataAction -like "*expiration*" -and $destMetadata.Expires -ne $sourceMetadata.Expires)
            {
                Update-AzKeyVaultSecret -VaultName $DestinationKeyVault -Name "$name$DestinationSuffix" -Expires $sourceMetadata.Expires | Out-Null
                Write-Host "Updated expiration for secret $name$DestinationSuffix in $DestinationKeyVault"
            }
        }
    }

    Write-Host ""
}