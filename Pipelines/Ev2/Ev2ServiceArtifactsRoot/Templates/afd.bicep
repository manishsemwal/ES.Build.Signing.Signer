// Must be globally unique
param afdEndpointName string
param cdnProfileName string
param originUri string
param originGroupName string
param originName string
param defaultRouteName string
param rateLimitThreshold int  = 50//TODO: This needs to be defined //TODO: Bicep needs to be converted to ARM template

var frontDoorSkuName = 'Premium_AzureFrontDoor'
var frontDoorWafName = 'wafFrontDoor'
var managedRuleSets = [
  {
    ruleSetType: 'Microsoft_BotManagerRuleSet'
    ruleSetVersion: '1.1'
  }
]
var rateLimitCustomRule = {
  action: 'Block'
  enabledState: 'Enabled'
  matchConditions: [
    {
      matchValue: [
        '0.0.0.0/0'
      ]
      matchVariable: 'SocketAddr'
      negateCondition: false
      operator: 'IPMatch'
      transforms: []
    }
  ]
  name: 'GlobalRateLimitRule'
  priority: 100
  rateLimitDurationInMinutes: 5
  rateLimitThreshold: rateLimitThreshold
  ruleType: 'RateLimitRule'
}

resource frontDoorWaf 'Microsoft.Network/FrontDoorWebApplicationFirewallPolicies@2024-02-01' = {
  name: frontDoorWafName
  location: 'global'
  sku: {
    name: frontDoorSkuName
  }
  properties: {
    managedRules: {
      managedRuleSets: managedRuleSets
    }
    customRules: {
      rules: [
        rateLimitCustomRule
      ]
    }
    policySettings: {
      enabledState: 'Enabled'
      mode: 'Detection'
      requestBodyCheck: 'Enabled'
      customBlockResponseBody: null
      customBlockResponseStatusCode: 403
      redirectUrl: null
      javascriptChallengeExpirationInMinutes: 30
      logScrubbing: null
    }
  }
}

resource cdn_profile_resource 'Microsoft.Cdn/profiles@2024-06-01-preview' = {
  name: cdnProfileName
  location: 'Global'
  sku: {
    name: frontDoorSkuName
  }
  properties: {
    originResponseTimeoutSeconds: 60
  }
}

resource afdEndpointResource 'Microsoft.Cdn/profiles/afdendpoints@2024-06-01-preview' = {
  parent: cdn_profile_resource
  name: 'fd-${afdEndpointName}'
  location: 'Global'
  properties: {
    enabledState: 'Enabled'
  }
}

resource cdn_profile_origin_group 'Microsoft.Cdn/profiles/origingroups@2024-06-01-preview' = {
  parent: cdn_profile_resource
  name: originGroupName
  properties: {
    loadBalancingSettings: {
      sampleSize: 4
      successfulSamplesRequired: 3
      additionalLatencyInMilliseconds: 50
    }
    sessionAffinityState: 'Enabled'
  }
}

resource placeholder_origin_resource 'Microsoft.Cdn/profiles/origingroups/origins@2024-06-01-preview' = {
  parent: cdn_profile_origin_group
  name: originName
  properties: {
    hostName: originUri
    httpPort: 80
    httpsPort: 443
    originHostHeader: originUri
    priority: 1
    weight: 1000
    enabledState: 'Enabled'
    enforceCertificateNameCheck: true
  }
}

// TODO: If we ever actually want to use AFD to abstract over multiple AKVs,
// we should instead take in a list of routes for each scenario and create them all.
// Right now all vault origins are added to the same route + origin group as a placeholder PoC.
// Each route (endpoint) should point only to origins that do the same thing 
// (i.e. have the same envType and stamp.purpose). Key vaults with the same envType+purpose
// could then be added to different origin groups based on region, which would enable geo-redundancy
// by setting up an afd geo-routing rule to the approprate origin group.
resource afd_route 'Microsoft.Cdn/profiles/afdEndpoints/routes@2021-06-01' = {
  name: defaultRouteName
  parent: afdEndpointResource
  dependsOn: [
    placeholder_origin_resource // This explicit dependency is required to ensure that the origin group is not empty when the route is created.
  ]
  properties: {
    originGroup: {
      id: cdn_profile_origin_group.id
    }
    supportedProtocols: [
      'Http'
      'Https'
    ]
    patternsToMatch: [
      '/*'
    ]
    forwardingProtocol: 'HttpsOnly'
    linkToDefaultDomain: 'Enabled'
    httpsRedirect: 'Enabled'
  }
}

resource profiles_AppDDoS_AFD_name_AppDDoS_af984446 'Microsoft.Cdn/profiles/securitypolicies@2024-06-01-preview' = {
  parent: cdn_profile_resource
  name: 'defaultSecurityPolicy'
  properties: {
    parameters: {
      wafPolicy: {
        id: frontDoorWaf.id
      }
      associations: [
        {
          domains: [
            {
              id: afdEndpointResource.id
            }
          ]
          patternsToMatch: [
            '/*'
          ]
        }
      ]
      type: 'WebApplicationFirewall'
    }
  }
}
