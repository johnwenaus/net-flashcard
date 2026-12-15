targetScope = 'subscription'

@description('Lowercase project prefix, including optional hyphens, used for resource names.')
@minLength(3)
@maxLength(13)
param projectName string = 'net-flashcard'

@description('Environment name used to isolate resources.')
@allowed([
  'dev'
  'prod'
])
param environmentName string = 'dev'

@description('Azure region for the resource group and resources.')
param location string = 'australiaeast'

@description('Valid contact email required by API Management. Replace the sample value before deployment.')
@minLength(6)
param apiManagementPublisherEmail string

@description('Publisher display name required by API Management.')
param apiManagementPublisherName string = 'net-flashcard'

@description('Maximum Flex Consumption scale-out instance count.')
@minValue(40)
@maxValue(1000)
param functionMaxInstances int = 40

@description('Flex Consumption worker memory in MB.')
@allowed([
  2048
  4096
])
param functionInstanceMemoryMB int = 2048

@description('Log Analytics data retention in days.')
@minValue(30)
@maxValue(730)
param logRetentionInDays int = 30

var resourceGroupName = 'net-flashcard-${environmentName}-rg'
var resourceToken = take(toLower(uniqueString(subscription().id, projectName, environmentName, location, resourceGroupName)), 13)
var storagePrefix = replace(toLower(projectName), '-', '')
var storageAccountName = 'st${take(storagePrefix, 6)}${environmentName}${take(resourceToken, 12)}'
var functionAppName = '${projectName}-${environmentName}-func-${resourceToken}'
var functionPlanName = '${projectName}-${environmentName}-plan-${resourceToken}'
var apiManagementName = '${projectName}-${environmentName}-apim-${resourceToken}'
var monitoringWorkspaceName = '${projectName}-${environmentName}-law-${resourceToken}'
var applicationInsightsName = '${projectName}-${environmentName}-appi-${resourceToken}'

resource targetResourceGroup 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
  tags: {
    application: projectName
    environment: environmentName
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage-${environmentName}'
  scope: targetResourceGroup
  params: {
    location: location
    storageAccountName: storageAccountName
    tableName: 'Flashcards'
    deploymentContainerName: 'function-packages'
  }
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring-${environmentName}'
  scope: targetResourceGroup
  params: {
    location: location
    workspaceName: monitoringWorkspaceName
    applicationInsightsName: applicationInsightsName
    retentionInDays: logRetentionInDays
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'function-app-${environmentName}'
  scope: targetResourceGroup
  params: {
    location: location
    functionAppName: functionAppName
    planName: functionPlanName
    apiManagementGatewayUrl: apiManagement.outputs.gatewayUrl
    maxInstances: functionMaxInstances
    instanceMemoryMB: functionInstanceMemoryMB
    storageAccountName: storage.outputs.storageAccountName
    storageBlobEndpoint: storage.outputs.blobEndpoint
    tableEndpoint: storage.outputs.tableEndpoint
    tableName: storage.outputs.tableName
    deploymentContainerName: storage.outputs.deploymentContainerName
    applicationInsightsName: monitoring.outputs.applicationInsightsName
    applicationInsightsConnectionString: monitoring.outputs.applicationInsightsConnectionString
  }
}

module apiManagement 'modules/api-management.bicep' = {
  name: 'api-management-${environmentName}'
  scope: targetResourceGroup
  params: {
    location: location
    serviceName: apiManagementName
    publisherEmail: apiManagementPublisherEmail
    publisherName: apiManagementPublisherName
    applicationInsightsName: monitoring.outputs.applicationInsightsName
    applicationInsightsConnectionString: monitoring.outputs.applicationInsightsConnectionString
  }
}

output resourceGroupName string = targetResourceGroup.name
output storageAccountName string = storage.outputs.storageAccountName
output functionAppName string = functionApp.outputs.functionAppName
output functionAppUrl string = functionApp.outputs.functionAppUrl
output apiManagementName string = apiManagement.outputs.serviceName
output apiManagementGatewayUrl string = apiManagement.outputs.gatewayUrl
output applicationInsightsName string = monitoring.outputs.applicationInsightsName
