using '../main.bicep'

param projectName = 'net-flashcard'
param environmentName = 'prod'
param location = 'australiaeast'
param apiManagementPublisherEmail = 'john.wen.aus@gmail.com'
param apiManagementPublisherName = 'net-flashcard Production'
param functionMaxInstances = 100
param functionInstanceMemoryMB = 2048
param logRetentionInDays = 90
