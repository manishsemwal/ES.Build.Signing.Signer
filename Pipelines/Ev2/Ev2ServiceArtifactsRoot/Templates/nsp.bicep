@description('The name of the NSP.')
param name string

@description('The location in which the NSP resource will be deployed.')
param regionName string

@description('An array of objects with Ids to associate.')
param resources array

@description('The profile to associate with the NSP.')
param profileName string

@description('The access mode for the NSP.')
param accessMode string

resource networkSecurityPerimeter 'Microsoft.Network/networkSecurityPerimeters@2023-08-01-preview' = {
  name: toLower(name)
  location: regionName
  properties: {}
}

resource networkSecurityPerimeter_DefaultProfile 'Microsoft.Network/networkSecurityPerimeters/profiles@2023-08-01-preview' = {
  parent: networkSecurityPerimeter
  name: profileName
  location: regionName
  properties: {}
}

// Logging network traffic is expensive, so only services designated as HVTs can create logging configurations. 
// Before enabling this, we'll need to onboard our service to the list of HVTs as per the process outlined here:
// https://eng.ms/docs/cloud-ai-platform/azure-core/azure-networking/sdn-dbansal/azure-virtual-network-manager/nsp-dataplane-library/articles/ns22tsg/nsp/nsplogging#enable-1p-logging

// resource networkSecurityPerimeterName_instance 'Microsoft.Network/networkSecurityPerimeters/loggingConfigurations@2023-08-01-preview' = {
//   parent: networkSecurityPerimeter
//   name: 'instance'
//   properties: {
//     enabledLogCategories: [
//       'NspPublicInboundPerimeterRulesDenied'
//       'NspPublicOutboundPerimeterRulesDenied'
//       'NspPublicInboundResourceRulesAllowed'
//       'NspPublicInboundResourceRulesDenied'
//       'NspPublicOutboundResourceRulesAllowed'
//       'NspPublicOutboundResourceRulesDenied'
//       'NspCrossPerimeterInboundAllowed'
//       'NspCrossPerimeterOutboundAllowed'
//       'NspPrivateInboundAllowed'
//       // disabling specific log categories as per NSP best practices:
//       // https://eng.ms/docs/cloud-ai-platform/azure-core/azure-networking/sdn-dbansal/azure-virtual-network-manager/nsp-dataplane-library/articles/ns22tsg/nsp/nsplogging
//       //'NspPublicInboundPerimeterRulesAllowed'
//       //'NspIntraPerimeterInboundAllowed'
//       //'NspOutboundAttempt'
//       //'NspPublicOutboundPerimeterRulesAllowed'
//       //'NspIntraPerimeterOutboundAllowed'
//     ]
//   }
// }

resource networkSecurityPerimeterName_resourceAssociation 'Microsoft.Network/networkSecurityPerimeters/resourceAssociations@2023-08-01-preview' = [for res in resources: {
  parent: networkSecurityPerimeter
  name: toLower('association-${substring(res.Id, (lastIndexOf(res.Id,'/')+1))}')
  properties: {
    privateLinkResource: {
      id: res.Id
    }
    profile: {
      id: networkSecurityPerimeter_DefaultProfile.id
    }
    accessMode: accessMode
  }
}]
