# Introduction 
This repo contains the ES Windows Build signing tools, does test validation of those tools, and does the aggregation of those tools into TheWays Nuget and Vpack packages.

# Getting Started
A guide for getting the code up and running:
1.	Clone the repo
2.	Open the solution ES.Build.Signing.sln in VS2022+
3.	Open test explorer to run tests

# Tools

| Tool          | Summary                                                                                                                                                                     | Code Name  |
|:--------------|:----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|:-----------|
| BootStrapCerts| Verifies all needed certificates are installed to do Authenticode signing in the Windows build and if missing, installs them.                                                | Aridhol    |
| SignCertInstaller| A tool used for downloading and installing secrets from an Azure Key Vault and installing certificates.                                                                  | Malkier    |
| Signer        | Prepares the inputs for ESRPClient and manages calling and reporting errors received from ESRPClient. Handles logging and telemetry for Windows Build signing operations. | TarValon   |
| ESRPClient    | (External) Manages the submission of requests to the PRSS / ESRP services.                                                                                                               | N/A        |
| SignTool      | (External) Used to use detached signatures and verify a file is signed.                                                                                                                  | N/A        |


# Build and Test
You will need to install certificates in administrator mode. See "Scripts\ImportAuthCertificate.ps1" and or a successful pipeline run to see how to install authentication certificates so your flight sign tests work properly.
In order to run "Scripts\ImportAuthCertificate.ps1", the [Azure Az PowerShell module](https://learn.microsoft.com/en-us/powershell/azure/install-az-ps?view=azps-9.5.0) must be installed on your machine.
If you are on a SAW, use \scripts\Install-AzModuleOnSaw.ps1 to install the Az module.

# Regression Suite
The razzle regression test suite runs in the CI pipeline and allows us to gate Signing Tools updates.

In the event of a test failure, use the following links for the error details:
For Signer related issues go to [Signing-Main Logs](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/Microsoft.OperationalInsights/workspaces/Signing-Main/logs)
For SignCertInstaller related issues go to [SignCertInstaller Logs](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/signcertinstaller/logs)
For BootStrapCerts related issues go to [BootStrapCerts](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Telemetry/providers/microsoft.insights/components/bootstrapcerts/logs)
For Rings related issues go to [Rings](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Rings/providers/Microsoft.OperationalInsights/workspaces/Rings/logs)
For more details go to [Razzle Data Insights](https://msit.powerbi.com/groups/me/apps/b3f1c122-5a3c-4d49-81bb-9cbefad265af/reports/56f2fc1c-e1a9-408c-8042-1dbe94cddb5c/ReportSection8fb6d9000e4b57b9d61e?experience=power-bi&filter=FaultProcess%2FProcessName%20eq%20%27signer.exe%27%20and%20FaultProcess%2FProcessExitCode%20eq%20%271%27)

# Contribute
Please reach out to ft_signing@microsoft.com

# Additional Documentation
Detailed documentation can be found in the obsidian vault:
- Download obsidian at https://obsidian.md/download
- Open vault at Docs\ES.Build.Signing