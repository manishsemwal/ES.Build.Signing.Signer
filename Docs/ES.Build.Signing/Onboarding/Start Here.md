- Understand the core [[Principles]] we follow for tools and processes
- Understand [[DRI Process]]
	- Understand the [[ICM Process]]
- Know how to search and resolve common errors [[Signing Errors]]
- Understand our tools and test cases [ES.Build.Signing.Signer - Repos (visualstudio.com)](https://microsoft.visualstudio.com/DefaultCollection/OSGTools/_git/ES.Build.Signing.Signer)
- Understand how tools are deployed via [[Rings]]
- Become familiar with the tool inputs
	- [[Build Configuration]]
- Understand how to rotate test certificates 
	- https://microsoft.sharepoint.com/:w:/t/wdg_core_es/build/EUJ_9W8cDlZFvHQWZV8utNoBh5bZ8kVqivAoE1zD_n2nlg?e=7Ez6FU
- Know the tools
	- [[Signer]]
	- [[SignCertInstaller]]
	- [[BootStrapCerts]]
	- [[ESRPClient]]
- Install test and flight certificates
	- Get access to [Core-ES-Signing-Dev](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/overview) Subscription & [es-dev-staging-auth](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Dev_Subscription_Resources/providers/Microsoft.KeyVault/vaults/es-dev-staging-auth/overview)  KeyVault. If you can't access them reach out to ft_signing@microsoft.com.
	- Open Windows PowerShell in Administrator mode.
	- To download authentication certificate run:
	  1. `Install-Module Az -AllowClobber` or if you are on a SAW, run \scripts\Install-AzModuleOnSaw.ps1 (re-run for each session)
	  2. `Connect-AzAccount` and login using microsoft credentials
	  3. `D:\ES.Build.Signing.Signer\Scripts\ImportAuthCertificate.ps1`
	- If ES.Build.Signing.sln has never been built, open it in Visual Studio 2022+ and build it to generate SignCertInstaller.exe.
	- To install required test and flight certificates run:
	  `D:\ES.Build.Signing.Signer\Pipelines\SignCertInstallerExeTest.ps1 -signCertInstallerExe "D:\ES.Build.Signing.Signer\SignCertInstaller\Exe\SignCertInstaller\bin\x64\Debug\net8.0-windows\win-x64\SignCertInstaller.exe" -keyVaultConfigFile "D:\ES.Build.Signing.Signer\SignCertInstaller\Exe\SignCertInstaller\akvconfigurations\IntegrationTest.json"`