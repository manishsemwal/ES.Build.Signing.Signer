<#
    .SYNOPSIS
    Mirror-KeyVaultContents automates mirroring of two key vaults contents
    
    .DESCRIPTION        
    Supplied source and destination key vault names and subscriptions are first
    validated in 'Driver', which then calls 'Get-CertificateNamesToImport'
    to retrieve the list of missing or reissued certificates identified in the 
    source key vault that will be transferred to the destination key vault in 
    'Import-Certificates'. One must be authenticated by running 
    'Connect-AzAccount' prior to executing this script, and have 'Get' and 
    'List' certificate permissions on both source and destination vaults as well as 
    'Import' and 'Update' certificate permissions from the destination key vault.
#>  

[CmdletBinding()]
param(
    [Parameter(Mandatory=$True)]
    [string]$SourceKeyVault, 
    [Parameter(Mandatory=$True)]
    [string]$SourceSubscription, 
    [Parameter(Mandatory=$True)]
    [string]$DestinationKeyVault,
    [Parameter(Mandatory=$True)]
    [string]$DestinationSubscription
)

Set-StrictMode -Version 2

function Get-CertificateNamesToImport { 
    <#
        .SYNOPSIS
        Returns an array containing names of certificates to transfer between key vaults

        .DESCRIPTION        
        Compares source and destination key vault certificate metadata and
        when the entry exists on both vaults fetches certificate data to 
        compare thumbprints.  Returns a hash table with the valut 
        entry name as the index and the set of tags and an indication if
        an update is needed.
    #>  

    [CmdletBinding()]
    param(
        [string]$SourceKeyVault = $script:SourceKeyVault, 
        [string]$SourceSubscription = $script:SourceSubscription, 
        [string]$DestinationKeyVault = $script:DestinationKeyVault,
        [string]$DestinationSubscription = $script:DestinationSubscription
    )

    #Connect 
    Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Connecting to vault '$SourceKeyVault' in subscription '$SourceSubscription'"
    Select-AzSubscription $SourceSubscription | Out-Null
    $SourceKeyVaultMetadata = Get-AzKeyVaultCertificate -VaultName $SourceKeyVault
    $SourceKeyVaultMetadataTable = @{}
    $SourceKeyVaultMetadata | %{$SourceKeyVaultMetadataTable[$_.Name] = Get-AzKeyVaultCertificate -VaultName $SourceKeyVault -Name $_.Name}

    Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Connecting to vault '$DestinationKeyVault' in subscription '$DestinationSubscription'"
    Select-AzSubscription $DestinationSubscription | Out-Null
    $DestinationKeyVaultMetadata = Get-AzKeyVaultCertificate -VaultName $DestinationKeyVault

    $CertificateOperations = @{};

    foreach($DestinationCertificate in $DestinationKeyVaultMetadata) {
        $CertificateOperation = @{Update = $false}
        if($SourceCertificate = $SourceKeyVaultMetadataTable[$DestinationCertificate.Name]) {
            if($SourceCertificate.Tags -ne $DestinationCertificate.Tags){
                #Record the tags on the source vault so they can be updated on the destination vault.
                $CertificateOperation.Tags = $SourceCertificate.Tags;
            }
            #Fetch the destination certificate data so that thumbprints can be compared.
            $DestinationCertificate = Get-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name $DestinationCertificate.Name
            if($SourceCertificate.Thumbprint -ne $DestinationCertificate.Thumbprint) {
                $CertificateOperation.Update = $true;
            }
            #Remove the entry if the thumbprints matched as all source entires not matched will be added for update.
            $SourceKeyVaultMetadataTable.Remove($DestinationCertificate.Name)
        }
        $CertificateOperations.Add($DestinationCertificate.Name, $CertificateOperation);
    }

    #Add all unmatched source entries as needing update and record tags.
    $SourceKeyVaultMetadataTable.Keys | %{$CertificateOperations.Add($_, @{Update = $true; Tags = $SourceKeyVaultMetadataTable[$_].Tags}) }

    return $CertificateOperations
}


function Import-Certificates { 
    <#
        .SYNOPSIS
        Copies certificates from the source key vault into the destination key vault 

        .DESCRIPTION        
        Given an array of certificate names retrieve their secrets from the 
        source key vault and import them into the destination key vault.
    #>  
    
    [CmdletBinding()]
    param(                   
        [hashtable]$CertificateOperations,       
        [string]$SourceKeyVault = $script:SourceKeyVault, 
        [string]$SourceSubscription = $script:SourceSubscription, 
        [string]$DestinationKeyVault = $script:DestinationKeyVault,
        [string]$DestinationSubscription = $script:DestinationSubscription
    )

    if($CertificateOperations.Count -eq 0) {
        Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] No certificate operations to run."
        return
    } 

    #Connect to source vault
    Select-AzSubscription $SourceSubscription | Out-Null

    foreach($CertificateName in $CertificateOperations.Keys) {

        if($CertificateOperations[$CertificateName].Update -eq $true) {
            #Retrieve certificate's secret from the source key vault and convert the secret from base64 encoding to byte array
            Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Retrieving Secret for Certificate '$CertificateName' from Key Vault '$SourceKeyVault' within Subscription '$SourceSubscription'"

            #Retrieve secret and convert to byte array
            $Secret = Get-AzKeyVaultSecret -VaultName $SourceKeyVault -name $CertificateName
            $SecretBytes = [Convert]::FromBase64String($Secret.SecretValueText)

            #Import certificate byte array 
            $X509Certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($SecretBytes, "", "Exportable,PersistKeySet")
        
            #Add the certificate to a collection and store the collection to avoid writing the certificate out to file system.
            $X509CertificateCollection = New-Object System.Security.Cryptography.X509Certificates.X509CertificateCollection 
            $X509CertificateCollection.Add($X509Certificate);
            $CertificateOperations[$CertificateName].CertificateCollection = $X509CertificateCollection
        }
    }

    #Connect to destination vault
    Select-AzSubscription $DestinationSubscription | Out-Null
    foreach($CertificateName in $CertificateOperations.Keys) {

        #Entries with CertificateCollection indicate an Import operation is needed.
        if([bool]($CertificateOperations[$CertificateName].Keys -contains "CertificateCollection")) {
            Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Importing Certificate '$CertificateName' to Key Vault '$DestinationKeyVault' within Subscription '$DestinationSubscription'"

            if([bool]($CertificateOperations[$CertificateName].Keys -contains "Tags")) {
                Import-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name $CertificateName -CertificateCollection $CertificateOperations[$CertificateName].CertificateCollection -Tag $CertificateOperations[$CertificateName].Tags | Out-Null
            }
            else {
                Import-AzKeyVaultCertificate -VaultName $DestinationKeyVault -Name $CertificateName -CertificateCollection $CertificateOperations[$CertificateName].CertificateCollection | Out-Null
            }
        }
        #Entries that only contain a Tags just need a tag update.
        elseif([bool]($CertificateOperations[$CertificateName].Keys -contains "Tags")) {
            Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Updating Certificate '$CertificateName' tags in Key Vault '$DestinationKeyVault' within Subscription '$DestinationSubscription'"
            Set-AzKeyVaultCertificateAttribute -VaultName $DestinationKeyVault -Name $CertificateName -Tag $CertificateOperations[$CertificateName].Tags | Out-Null
        }
    }
}


function Driver{
    <#
        .SYNOPSIS
        Sanity check of script-supplied parameters before calling key vault consolidation functions

        .DESCRIPTION
        Checks supplied parameters against key vault name, signing, and subscription 
        information before calling 'Get-CertificateNamesToImport' and 'Import-Certificates'
    #> 
    
    [CmdletBinding()]
    param(
        [string]$SourceKeyVault = $script:SourceKeyVault, 
        [string]$SourceSubscription = $script:SourceSubscription, 
        [string]$DestinationKeyVault = $script:DestinationKeyVault,
        [string]$DestinationSubscription = $script:DestinationSubscription
    ) 

    Import-Certificates (Get-CertificateNamesToImport)
    Write-Host "[$(Get-Date ([datetime]::UtcNow) -UFormat "%m/%d/%Y %R:%S")] Mirror-Certificates Complete"
}


Driver
