# Import the necessary namespace for certificate handling
Add-Type -TypeDefinition @"
    using System;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;
"@

# Define the template OID you're searching for
$templateInfoOid = "1.3.6.1.4.1.311.21.7"

# Replace with the actual OID you want to search for
$searchTemplateOid = "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.3163957.10258795" 

# Function to parse the template information extension
function Get-CertificateTemplateOid {
    param($extension)

    # Convert the raw bytes to an OID string
    $oid = New-Object System.Security.Cryptography.AsnEncodedData $extension.Oid,  $extension.RawData
    $oidDecoded = $oid.Format($false)

    #Write-Host "oidDecoded: $oidDecoded"

    # Look for the template OID in the decoded data
    if ($oidDecoded -like "*$searchTemplateOid*") {
        return $true
    }
    else {
        return $false
    }
}

# Open the 'My' certificate store for the current user
$store = New-Object System.Security.Cryptography.X509Certificates.X509Store "My", "CurrentUser"
$store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadOnly)

$matchingCerts = $store.Certificates | Where-Object {
    $_.Extensions | Where-Object {
        $_.Oid.Value -eq $templateInfoOid
    }
}

$found = $false
# Check if any certificates were found
if ($matchingCerts.Count -gt 0) {
    # Display matching certificates
    foreach ($cert in $matchingCerts) {
        $templateExtension = $cert.Extensions | Where-Object { $_.Oid.Value -eq $templateInfoOid }
        if (Get-CertificateTemplateOid -extension $templateExtension) {
            Write-Output "Found certificate with matching template OID: $($cert.Subject)"
            Write-Output "Thumbprint: $($cert.Thumbprint)"
            Write-Output "Issuer: $($cert.Issuer)"
            Write-Output "NotBefore: $($cert.NotBefore)"
            Write-Output "NotAfter: $($cert.NotAfter)"
            Write-Output "-----------------------------"
            $found = $true
        }
    }
}

if(-not $found) {
    Write-Output "No certificates found with the template OID: $searchTemplateOid"
}

# Close the certificate store
$store.Close()