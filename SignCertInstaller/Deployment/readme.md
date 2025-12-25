# EV2 Sign Cert Installer Deployment Guide
This document contains an explaination of how to deploy the resources required to enable Sign Cert Installer.

## Preparing
Clone this repo locally.

Then follow the steps here: [Get latests EV2 PowerShell cmdlets](https://ev2docs.azure.net/references/cmdlets/Intro.html#get-latest-cmdlets)

## Deploying
You can deploy production or development

### Development
There are a few things you will need to manually change in the files before you can do a development deployment.

> Replace all instances of `@@DEV-ALIAS@@` in the Dev folder in the 2 files `Dev/Rollout.json` and `Dev/ServiceModel.json` and `ScopeBinding.json` with your alias.

Then run the following command

> New-AzureServiceRollout -ServiceGroupRoot . -RolloutSpec Dev/Rollout.json -RolloutInfra Test -WaitToComplete

### Production
> **ATTENTION**: This deploys to production! You should test this before deploying. Follow these steps for testing
> 1. Modify the `Prod/ServiceModel.json` and change in the json all `$.serviceResourceGroups[*].azureResourceGroupName` to point to different resource groups. 
> 2. Modify the `ScopeBindings.json` and change the `__KV_PREFIX__` option to something else to avoid name collision. Example:
> * `es-test` => `trial-es-test`
> * `es-flight` => `trial-es-flight`
> * `es-prod` => `trial-es-prod`
> 3. Deploy the trial by running the command
> > New-AzureServiceRollout -ServiceGroupRoot . -RolloutSpec Prod/Rollout.json -RolloutInfra Production -WaitToComplete
> 4. Validate your results by visiting the portal and finding the keyvaults you created.
> 5. Delete the trial resources from azure

Revert your changes and Run the following command:

> New-AzureServiceRollout -ServiceGroupRoot . -RolloutSpec Prod/Rollout.json -RolloutInfra Production -WaitToComplete

## Verifying
The powershell should yield no errors, and you should get a confirmation message on the command line. You will also receive a mail that the deployment was completed.

Then visit the [Azure Portal](https://portal.azure.com) to verify the resources landed in the correct spot.