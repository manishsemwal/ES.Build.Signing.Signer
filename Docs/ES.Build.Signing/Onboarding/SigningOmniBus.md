# Signing Task Omnibus

## Change signing level for a branch
- [Edit Schedule Page](https://buildsvc.azurewebsites.net/ScheduledBuilds.aspx?branch=rs_es_ostools_dev2&hide=true)
 
## Change signing level details
- [Edit Build Options](https://buildsvc.azurewebsites.net/admin/BuildOptionsDefinitionManagement.aspx)

## Update Signing tools in Rings
- [Signing Pipeline](https://dev.azure.com/microsoft/OSGTools/_build/results?buildId=81248487&view=logs&j=3dc8fd7e-4368-5a92-293e-d53cefc8c4b3&t=48840e9c-b8d8-5b2a-70df-ace96daeb88f)
- [Rings signingTools envelope](https://dev.azure.com/microsoft/osgtools/_git/ES.Build.Rings.Configuration?path=/rings/signingTools/0/ES.Build.TheWays.manifest)

## Update Prime signing configuration
- [Prime Configuration](https://dev.azure.com/microsoft/CIServices/_git/CIServices.Configuration?path=%2Fmicrosoft%2FOS%2Fos.2020%2Fperimeter%2Fbuildxl_configuration&version=GBmain&_a=contents)

## Investigate an error with a Signing Tool
- [Link to BootstrapCerts telemetry](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/bootstrapcerts/logs)
- [Link to SignCertInstaller telemetry](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/signcertinstaller/logs)
- [Link to Signer telemetry](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/TarValon/logs)
 
## Investigate a Certificate
- [Link to Dev Staging KeyVault](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Dev_Subscription_Resources/providers/Microsoft.KeyVault/vaults/es-dev-staging/overview)
  - Test
  - ESRP
  - Root/Intermediate

## Adding a Permission to a KeyVault
- [Link to Dev Staging KeyVault](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Dev_Subscription_Resources/providers/Microsoft.KeyVault/vaults/es-dev-staging/overview)
 
## Adding an intermediate or root certificate
- file => base64string
```ps1
$b64 = [System.Convert]::ToBase64String((Get-Content -Path "myroot.cer" -Encoding Byte -Raw))
Write-Host $b64
# or
Set-Content -Path "myroot.base64" -Value $b64 -NoNewLine
```

- base64string => file
```ps1
$b64 = ".... very long text ....";
# or
$b64 = Get-Content -Path "myroot.base64"
Set-Content -Path "myroot.cer" -Value ([System.Convert]::FromBase64String($b64)) -Encoding Byte
``````
 
## Administering OneCert (SAW)
- [Link to OneCert](http://aka.ms/onecert)
  - SSL Cert
  - ESRP Cert
 
## Administering an ESRP Client
- [Link to ESRP Portal](http://aka.ms/esrpportal)
  - Add KeyCode
 
## Setting up an ESRP Certificate
- [Link to Dev Staging KeyVault](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Dev_Subscription_Resources/providers/Microsoft.KeyVault/vaults/es-dev-staging/overview)
  - SSL Cert (private issuer)
  - RSC Cert (public issuer)
 
## Creating Test Certificates
- [Test Cert Renewal Doc](https://microsoft.sharepoint.com/:w:/r/teams/wdg_core_es/build/_layouts/15/Doc.aspx?sourcedoc=%7B6FF57F42-0E1C-4556-BC74-16655F2EB4DA%7D&file=TestCertRenewal.docx&action=default&mobileredirect=true&share=IQFCf_VvHA5WRbx0FmVfLrTaAX0oQAjK1KQ4DzdO-446tIU)