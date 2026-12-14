using '../main.bicep'

param projectName = 'net-flashcard'
param environmentName = 'dev'
param location = 'australiaeast'
param apiManagementPublisherEmail = 'john.wen.aus@gmail.com'
param apiManagementPublisherName = 'net-flashcard Development'
param functionMaxInstances = 40
param functionInstanceMemoryMB = 2048
param logRetentionInDays = 30
