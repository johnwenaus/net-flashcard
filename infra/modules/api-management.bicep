@description('Azure region for API Management.')
param location string

@description('Globally unique API Management service name.')
param serviceName string

@description('Contact email required by API Management.')
@minLength(6)
param publisherEmail string

@description('Publisher display name required by API Management.')
param publisherName string

resource apiManagement 'Microsoft.ApiManagement/service@2024-05-01' = {
  name: serviceName
  location: location
  sku: {
    name: 'Consumption'
    capacity: 0
  }
  properties: {
    publisherEmail: publisherEmail
    publisherName: publisherName
    publicNetworkAccess: 'Enabled'
    virtualNetworkType: 'None'
  }
}

output serviceName string = apiManagement.name
output gatewayUrl string = 'https://${apiManagement.name}.azure-api.net'
