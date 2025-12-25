using '../Templates/keyvault.bicep'

param vaults = [ '__VAULT.LIST__' ]
param regionName = '__REGION__'
param logAnalyticsResourceId = '__LOG_ANALYTICS_WORKSPACE_ID__'

param prefix =  '__PREFIX__'
param suffix =  '__SUFFIX__'
