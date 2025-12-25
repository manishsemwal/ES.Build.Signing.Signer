param profileName string
param originGroupName string
param originName string
param originHost string

resource originGroupResource 'Microsoft.Cdn/profiles/originGroups/origins@2024-06-01-preview' = {
  name: '${profileName}/${originGroupName}/${originName}'
  properties: {
    hostName: originHost
    httpPort: 80
    httpsPort: 443
    originHostHeader: originHost
    priority: 1
    weight: 1000
    enabledState: 'Enabled'
    enforceCertificateNameCheck: true
  }
}
