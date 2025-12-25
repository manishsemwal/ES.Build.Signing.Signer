# Task: Test Certificate Rotation
This document walks through the steps of performing a Windows test certificate rotation. It is important to perform these steps at least 3 months ahead of certificate expiration to allow for source changes that may need to be made to accomodate the new set of certificates. Rotating test certificates in a contained and verifiable fashion will help ensure that multiple build environments can continue without incident.

## Permissions
Membership in the following groups may be necessary for various operations involved in test certificate rotation:
- [PME] [Core-ES-Build-Signing-PME](https://aka.ms/oneidentity)
    - Needed to access the CALM portal on behalf of the Windows Build Signing team
    - Needed for approving Approval Service requests when queuing release pipelines
- [PME] [Core-ES-Build-Signing-Approvers](https://aka.ms/oneidentity)
    - Needed to approve CALM requests once they are submitted and approved by the CALM feature team. Ideally this should be someone other than the individual who made the request.
- [MSFT] [Windows Build Signing - Release Submitters](https://coreidentity.microsoft.com/manage/Entitlement/entitlement/windowsbuild-sybq)
    - Core Identity entitlement needed to approve release pipeline deployment stages

## Key Partners & Stakeholders
Before you start, please prepare a [Breaking Change Notice](https://www.osgwiki.com/wiki/Breaking_Change_Notification) and share with it with our partners who rely on test certificates. Feel free to [make a copy of the last BCN](https://microsoft.visualstudio.com/OS/_workitems/edit/56052159/) and update where necessary. It will also be helpful to preemptively create an [IcM](https://portal.microsofticm.com/imp/v5/incidents/details/592551421/summary) that can be used to parent any incidents related to rotation. Below are the teams you should notify:

| Environment | Teams Thread | Team Alias
|-------------|--------------|------------
| IC Razzle | [ToolBenders/Razzle DRI Check-in](https://teams.microsoft.com/l/message/19:meeting_NDg0ZTlmZTAtMjllZi00YWI0LTllOGUtZjY1MTk5MTg5MGZh@thread.v2/1741720310688?context=%7B%22contextType%22%3A%22chat%22%7D) | razzle@microsoft.com
| Official Lab | [Official Lab Combined DRI Chat](https://teams.microsoft.com/l/message/19:50225bbb5ae6459aa800ec9347ab206b@thread.v2/1741733183071?context=%7B%22contextType%22%3A%22chat%22%7D) | esbldteam@microsoft.com
| PRIME | [Prime Combined DRI Chat](https://teams.microsoft.com/l/message/19:e5d4643d1332456a8d69fbd8d9eb83cf@thread.v2/1741724703236?context=%7B%22contextType%22%3A%22chat%22%7D) | primebxlhot@microsoft.com
| FastBuild | [Fastbuilds and Test Cert updates](https://teams.microsoft.com/l/message/19:039a5464661e46b9b5aa8f59bbd91ae2@thread.v2/1740508899015?context=%7B%22contextType%22%3A%22chat%22%7D) | fasteng@microsoft.com
| Packaging | [Windows TCR - Packaging](https://teams.microsoft.com/l/message/19:314ff2534d664e1099f3163e04b21101@thread.v2/1741629099717?context=%7B%22contextType%22%3A%22chat%22%7D) | CorePackagingDRI@service.microsoft.com

## Know Before You Go - PKCS#10 Generation and Private Key Storage 
 We generate two sets of certificates. One set is issued for non-production environments (i.e. MSFT Azure Tenants, IC scenarios), and one set is issued for production environments (i.e. PME based build systems like Official Lab and PRIME). It is very important that private key material intended for one environment do not cross tenant boundaries. Improper storage, transmission, or usage of these keys can result in a sev25 filed on our service that will require us to revoke the exposed certificates and restart this entire process (ask me how I know 🙃). Luckily, we have tooling and automation that can help us ensure this does not happen.

## Queue OneBranch Official Release Pipelines 
TestCertificateRotator is a OneBranch release pipeline that generates Windows test certificates and deploys them to existing keyvaults by "vaultSet", which corresponds to each build environment we support. Each deployment stage is gated by an [ADO environment approval](https://learn.microsoft.com/en-us/azure/devops/pipelines/process/approvals?view=azure-devops&tabs=check-pass). There are two versions of this pipeline:
- [TestCertificateRotator-MSFT](https://microsoft.visualstudio.com/OSGTools/_build?definitionId=145913): For MSFT/Non-Production vaults. Today, this includes IC, FastBuild (MSFT), and Packaging (MSFT) vaults.
- [TestCertificateRotator-PME](https://microsoft.visualstudio.com/OSGTools/_build?definitionId=146364&_a=summary): For PME/Production scenarios. Requires an additional approval service gate to run. This includes vaults for PRIME, In-Dev Lab, In-Market Lab, Packaging, and FastBuild

### Steps:
__1. Start PME and MSFT deployment pipelines.__

Before queuing each rotator release pipeline, ensure that the vault sets are up to date and in an order that supports your intended validation plan and release order. For example, the ingestion/validation vaults should always come before their respective production vaults. At the time of writing, the default pipeline arguments will already include all the vaults in the correct order. 

| MSFT Example | PME Example
|----|----
|![Screenshot of MSFT pipeline parameters](../Images/DeploymentOrderMSFT.png) | ![Screenshot of PME pipeline parameters](../Images/DeploymentOrderPME.png)

__*Filtering Certificates*__
There are special cases where you may want to generate only a subset of the available certificates. To achieve this, you can provide a certificate name regex to match only a desired set when queueing the pipeline. Typically this can remain unchanged 🙂

![Screenshot of the certificate filter pipeline parameter](../Images/CertificateFilterParam.png)

__2. Approve __Generate__ Stage.__

The generate stage will create a new set of self-signed test certificates in the staging vault specified in the pipeline parameters. These certificates will stay here in a pending state until they are merged with a CA-signed version of their public key in a later step. The generate stage will require JIT elevation to [ADO-MICROSOFT-OSGTOOLS-PA-JIT](https://ms.portal.azure.com/#view/Microsoft_AAD_IAM/GroupDetailsMenuBlade/~/Overview/groupId/7067f236-6dea-4975-bb74-f940f84418e2). Once you have obtained that, you may approve the __Generate__ stage:

![Screenshot of ADO Generate stage approval](../Images/GenerateAdoApproval.png)

For the PME pipeline, an additional Approval Service gate must pass before the stage can run. You will need to someone in the [Core-ES-Build-Signing-Approvers](https://aka.ms/oneidentity) to open the link on a SAW machine and approve the requset using their PME credentials:

![Screenshot of Approval Service Generate stage approval](../Images/GenerateApprovalService.png)

Once the __Generate__ stage finishes, __do not approve additional stages before completing the steps described in the next session.__ The self-signed certificates will be located in the staging vault, and the public key/PKCS#10 requests will be located in a storage account blob under [pending-certificate-requests/](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/TestCertificateOps/providers/Microsoft.Storage/storageAccounts/certops/storagebrowser)\<ADOBuildId>. You may need to use your elevated JIT access to grant yourself the [Storage Blob Data Contributor](https://ms.portal.azure.com/#view/Microsoft_Azure_AD/RolePermissionsLandingBlade/allowRoleSelection//priorityRoles/%5B%5D/roleId/%2Fsubscriptions%2F3f01c831-e426-4e17-99dd-de39d98c4ead%2Fproviders%2FMicrosoft.Authorization%2FroleDefinitions%2Fba92f5b4-2d11-453d-a403-e96b0029c9fe/scope/%2Fsubscriptions%2F3f01c831-e426-4e17-99dd-de39d98c4ead/showLinks/) role.

## Submit CALM Requests

Hopefully by the time you are reading this we will have worked with CALM/PRSS to automate this step using the CALM API directly from the pipeline. If not, you will need to make sure you have access to [pending-certificate-requests/](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/TestCertificateOps/providers/Microsoft.Storage/storageAccounts/certops/storagebrowser)\<ADOBuildId>. This blob contains the request files that will need to be submitted to CALM. Once submitted to CALM, you will need to wait about a week for fulfillment, after which you will merge the signed public certificates with the private pending certificates stored in the staging vault.

### Steps:
__1. Install Microsoft Azure Storage Explorer from __Software Center__ on your SAW machine.__

From there, you can find the blob folder structures for each pipeline. 

![Screenshot of Microsoft Azure Storage Explorer in SAW Software Center](../Images/SAWStorageExplorer.png)

__2. Navigate to each pipeline's folder under [pending-certificate-requests/](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/TestCertificateOps/providers/Microsoft.Storage/storageAccounts/certops/storagebrowser)\<ADOBuildId>.__

Download the folder structure that matches your pipeline's build ID. ___MAKE SURE TO KEEP YOUR MSFT CERTIFICATES SEPARATE FROM YOUR PME CERTIFICATES___

![Screenshot of blob folder structure](../Images/PendingCertsBlob.png)

__3. Identify the unique requests need to be made to CALM.__

Each individual CALM submission can have certificates with at most one hash algorithm and intended CA. These groupings are already done for you. Each leaf directory in the blob represents an individual request that must be made to CALM. Today, two requests must be made per set of test certificates (total of four when requesting both MSFT and PME).

| Request 1 (SHA256, Windows Testing PCA 2010) | Request 2 (SHA384, Windows Testing PCA 2024)
| --- | ---
| ![Screenshot of Sha256 req files](../Images/Sha256Reqs.png) | ![Screenshot of Sha384 req files](../Images/Sha384Reqs.png) 

__4. Login to the [CALM portal](https://calm.corp.microsoft.com/) using your PME credentials.__

Select "Create New Certificate Request" for each request. Please make sure that you leave a descriptive comment indicating the environment the certificates are for __and the build id that generated the certificate__. For the additional fields, see the examples below.   

| Request 1 (SHA256, Windows Testing PCA 2010) | Request 2 (SHA384, Windows Testing PCA 2024)
| --- | ---
| ![Screenshot of Sha256 CALM Submission](../Images/Sha256Calm.png) | ![Screenshot of Sha384 CALM Submission](../Images/Sha384Calm.png)

__5. Submit requests and wait for approvals.__

There are three approvals that must happen before your certificate requests can be fulfilled. The first is a pre-approval from CALM team, followed by an approval from someone with membership in [Core-ES-Build-Signing-Approvers](https://aka.ms/oneidentity). Lastly, a final approval must be made from the CALM team before the certificate can be fulfilled. Please be patient as fulfillment is a manual process that involves CALM devs physically entering a secure air-gapped facility. This process typically takes about a week.

__6. Communicate status to stakeholders.__

Now would be a good time to reach to the above aliases to let them know that new certificates have been requested, and that they should expect the certificate testing/validation process to happen soon. 

## Merge Public Keys:

Once the certificates are fulfilled (i.e. public keys are signed by the requested CA), the team will receive a notification that they are ready to be downloaded from the CALM portal. Once that happens, you must upload the public certificates to a specific blob container and then resume the pipeline by approving the __Merge__ step. This is the final manual step involved in the certificate generation process.

### Steps:
__1. Download the signed public certificates from the CALM portal.__

Navigate to "Completed Requests" in the CALM portal: 

![Screenshot of the "Completed Requests" section in CALM](../Images/CalmCompletedReqs.png)

Double check that the description matches the request that you expect (Again, don't mix up the PME/MSFT requests). Set "Number of Csr Files" to 100, then click the checkbox next to "Certificate" to select all items. Sometimes the UI glitches and you need to switch between some other number then back to 100.

![Screenshot of a certificate request submission in CALM](../Images/SelectCalmCsr.png)

Hit the donwload button. Due to the UI bug mentioned above, it is important to double check that all expected certificates were downloaded, not just the ones displayed on the UI. There should be about ~58(SHA256) + ~4(SHA384) certificates between both requests. 

__2. Move certificates to an appropriate location.__

Place the SHA256 and the SHA384 certificates into the same directory for each tenant environment. There should be two directories total - One for the MSFT pipeline, and one for the PME pipeline.

__3. Rename .cer files.__

Run the following Powershell command to make sure the certificate names are in the correct format matching the CertificateInfo files used by signer (TODO: should probably handle this in CertRequester instead). We only care about modifying the .cer files, so you can leave the rest unchanged:

`Get-ChildItem -Path "." -Filter "*.cer" | Rename-Item -NewName { $_.Name -replace '_.*\.cer$', '.cer' }`

![Screenshot of renamed .cer files](../Images/RenamedCer.png)

__4. Upload the public certificates to the storage account.__

For each of the directories you created, use the Microsoft Azure Storage Explorer to upload all the files to [signed-public-certs](https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/TestCertificateOps/providers/Microsoft.Storage/storageAccounts/certops/storagebrowser)/\<PipelineBuildID>.

![Screenshot of uploading certificates to storage account](../Images/UploadCerFiles.png)

__5. Approve the merge stage.__

Now that the public certificates have been placed in a location known to the release pipelines, you can return to your pipeline and approve the "Merge" stage. Once this stage is complete, the staging vault will contain a fresh set of Windows test certificates signed by the relevant CAs.

## Ingestion and Validation.

Now that we have our fully CA signed test certificates, we are ready to add them to our ingestion and validation vaults and begin testing for each of our scenarios.

### Steps:
__1. Approve ingestion deployment stages.__

Use the same ADO approval process to approve only the ingestion stages. It's a good idea to spot-check the vaults once this stage finishes to ensure that the certificates have been updated and have all the expected tags (i.e. CertificateType=Leaf).

__2. Work with each team to run validation builds targetting their environment.__

Specific instructions are WIP, as this is usually an informal ad-hoc process. In general, this process involves asking environment owners to queue isolated builds using the [ingestion AKV configurations](../../SignCertInstaller/Exe/SignCertInstaller/akvconfigurations/) which point to our validation vaults that we just deployed to. Typically, we try to validate in as many Windows releases as possible. We have plans to formalize and document this process in the future ([Deliverable 56758183: Streamline/Automate Test Certificate Validation](https://dev.azure.com/microsoft/OS/_workitems/edit/56758183)).

For notes on what we've done in the past, please visit the [legacy test certificate renewal doc](https://microsoft.sharepoint.com/:w:/t/wdg_core_es/build/EUJ_9W8cDlZFvHQWZV8utNoBh5bZ8kVqivAoE1zD_n2nlg?e=rJMd1n).

## Communicate and Deploy 🚀

Before deploying to any non-ingestion stage, it is important that we communicate our validation status and give stakeholders enough notice. When in doubt, overcommunicate. Once you and your stage's owners are confident that enough validation has been completed, you may approve the deployment stage. Please let your DRI know about any deployments and make sure to pay close attention to signing telemetry in the hours after deployment.

## Special Cases (optional)
- TODO: Signing Health Queries
- TODO: LastUpdate Documentation
- TODO: CertificateMigrator (Not generation, just copying certs)
