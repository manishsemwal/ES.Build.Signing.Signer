# Ev2 NSP Deployment Guide

This document outlines the necessary steps and components to modify for Ev2 network security perimeter (NSP) deployments in this repository.

## If you need to create a new NSP ring:

Creating a new network security perimeter ring involves several configuration changes across different files. Here's a breakdown of the major components:

1. **Code changes:**

    1.  **Ring configuration file**:
        *   Create a new `.jsonc` file under Ring configs, like `Pipelines/Ev2/Ev2ServiceArtifactsRoot/RingConfigs/PME/nsp-ingest-pme.jsonc`.
            *   This file defines the ring-specific parameters, such as `subscription`, `geographics`, and references to resources.

    1.  **Register ring script:**
        *   In `Pipelines/Ev2/RegisterRings.ps1`
            * Add a new entry for your ring in the appropriate array (e.g., `$prodRings` or `$testRings`).

    1.  **Update the rollout specification:**
        *   Edit `Pipelines/Ev2/Ev2ServiceArtifactsRoot/RolloutSpecs/nsp.rolloutSpec.jsonc`.
            *   Add the new ring to the `ringScope` section. This ensures the ring is included in the deployment sequence.

    1.  **Update the stage map:**
        *   Modify the appropriate stage map file (`StageMap.Prod.json` or `StageMap.NonProd.json`) located in `Pipelines/Ev2/Ev2ServiceArtifactsRoot/Ev2Setup/`.
            *   Update the `rings` and `stages`. This controls which deployment stage the ring belongs to.
        *   Once you made changes to the stage map, please remember to bump up the version number!

1. **Create and Register Rings (Click [here](https://ev2docs.azure.net/features/rollout-orchestration/progression.html?tabs=rings) to learn more about ring-based progression in Ev2)**

    1.  **Make sure you have cmdlets installed:**
        *   If you haven't done this step before, [download the cmdlets](https://ev2docs.azure.net/references/cmdlets/Intro.html), unzip and run the `AzureServiceDeployClient.ps1` under directory `Ev2_Powershell`

    1. **Get to know what rings are already registered, delete the unwanted ones:**
        *   Windows Build Signing Service ID: `34d1112d-5d33-4534-89fc-88a1bab58688`
        *   In Powershell, run `Get-AzureServiceRing -ServiceIdentifier {MyServiceId} [ -Ring {MyRingName} ] [ -ServiceGroup {MyServiceGroupName} ]` to retrieve all rings that are already registered
        *   In Powershell, run `Remove-AzureServiceRing -ServiceIdentifier {MyServiceId} -Ring {MyRingName} [ -ServiceGroup {MyServiceGroupName} ]` to remove certain rings if you need
    
    1. **Register rings:**
        *   In Powershell, run the `RegisterRings.ps1` to register rings. If certain rings were already registered, errors on those ring names are expected.
        *   If you're registering a ring in PME, you'd need to do these as preliminary steps:
            *   Make sure you're among *[the Release Submitters](https://microsoftservicetree.com/services/34d1112d-5d33-4534-89fc-88a1bab58688/metadata/SecurityGroup_ReleaseSubmitters)*
            *   Go to [published artifacts](https://microsoft.visualstudio.com/OSGTools/_build/results?buildId=130631904&view=artifacts&pathAsName=false&type=publishedArtifacts) (you can change the pipeline buildId to any successful run with prod stage), download the `RegisterRings.ps1`, copy the signature at the bottom of the file, paste it in the back of your `RegisterRings.ps1`.

    1. **Start the deployment**
        *   Go to [the Ev2 Pipeline](https://microsoft.visualstudio.com/OSGTools/_build?definitionId=140960&_a=summary), run the pipeline with rings selected based on your deployment, like this: ![](./assets/rings_selection.png)
        *   Unselect the stage based on your deployment, like this: ![](./assets/stages_selection.png)
        *   Click `Run` to start the deployment. If you're deploying PPE resources, make sure  you're among *[the Release Submitters](https://microsoftservicetree.com/services/34d1112d-5d33-4534-89fc-88a1bab58688/metadata/SecurityGroup_ReleaseSubmitters)*
        *   Someone else needs to manually approve the deployment from the pipeline logs. If it's in PPE, the approver needs JIT approval to join the PME group *[Release Approvers](https://microsoftservicetree.com/services/34d1112d-5d33-4534-89fc-88a1bab58688/metadata/SecurityGroup_ReleaseApprovers)* needs to approve the deployment from the pipeline logs.
    
    1. **Monitor the deployment status thru Ev2 portal:**
        *   Once the deployment is manually approved, we'll see the process of the deployment in [Ev2 Portal](https://ra.ev2portal.azure.net/#/Test,Prod/34d1112d-5d33-4534-89fc-88a1bab58688/Microsoft.ES.Build.Signing), like this: ![](./assets/ev2_portal.png)

## If you need to add a new resource in a geographic area:

Adding a new resource, such as a Key Vault, to an existing ring in a new geographic location requires updating the ring's configuration.

**If you're adding a new resource in a new subscription, you need to create new rings for them.**

1.  **Update the ring configuration file:**
    *   Locate the `.jsonc` file for the ring you want to modify under `Pipelines/Ev2/Ev2ServiceArtifactsRoot/RingConfigs/`.
    *   Add a new entry for the resource under the desired geographic region (e.g., `westus3`, or create a new geographic region).

1.  **Update ring registration (if necessary):**
    *   If the new geographic area is not already listed in the `Location` for the ring in `Pipelines/Ev2/Ev2ServiceArtifactsRoot/Ev2Setup/RegisterRings.ps1`, you will need to add it there.

## If you need to add a ring-based parameter

Adding a new parameter (that can be configured per ring) involves these steps:

1.  **Add the parameter in the bicep template:**
    *   In `Pipelines/Ev2/Ev2ServiceArtifactsRoot/Templates/nsp.bicep`, define the parameter and make sure it's passed in through `networkSecurityPerimeterName_resourceAssociation`

1.  **Update bicep parameters file (if necessary):**
    *   The main parameter file `Pipelines/Ev2/Ev2ServiceArtifactsRoot/Parameters/nsp.bicepparam` might need to be checked to ensure it doesn't contain a value that should now be ring-specific.

1. **Update scope binding**
    * In `Pipelines/Ev2/Ev2ServiceArtifactsRoot/ScopeBindings.jsonc`, define how do you need the parameter to be parsed.

1.  **Add parameter to ring configurations:**
    *   For each ring configuration file (`.jsonc`) under `Pipelines/Ev2/Ev2ServiceArtifactsRoot/RingConfigs/`, add the new parameter and its value. This allows each ring to have a different value for the same parameter (e.g., `"accessMode": "Enforced"`).