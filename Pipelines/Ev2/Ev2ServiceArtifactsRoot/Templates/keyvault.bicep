param vaults array
param prefix string
param suffix string
param regionName string

@description('The resource id of the log analytics workspace to associate for diagnostic settings.')
param logAnalyticsResourceId string


resource keyVaults 'Microsoft.KeyVault/vaults@2024-04-01-preview' = [for akv in vaults: {
  name: '${prefix}-${akv.purpose}-${suffix}'
  location: regionName
  properties: {
    sku: {
      family: 'A'
      name: 'premium'
    }
    tenantId: '72f988bf-86f1-41af-91ab-2d7cd011db47'
    enableRbacAuthorization: true
    enabledForTemplateDeployment: true
  }
}]

resource keyVaultDiagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = [for i in range(0,  length(vaults)): {
  scope: keyVaults[i]
  name: 'keyvault-diagnostics'
  properties: {
    workspaceId: logAnalyticsResourceId
    logs: [
      {
        categoryGroup: 'allLogs'
        enabled: true
      }
    ]
  }
}]

output deployedVaults array = [for i in range(0,  length(vaults)): {
  hostName: replace(replace(keyVaults[i].properties.vaultUri, 'https://', ''), '/', '')
  id: keyVaults[i].id
}]
