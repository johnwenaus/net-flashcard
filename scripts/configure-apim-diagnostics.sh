#!/usr/bin/env bash
set -euo pipefail

: "${AZURE_SUBSCRIPTION_ID:?AZURE_SUBSCRIPTION_ID is required}"
: "${AZURE_RESOURCE_GROUP:?AZURE_RESOURCE_GROUP is required}"
: "${AZURE_APIM_NAME:?AZURE_APIM_NAME is required}"

service_id="/subscriptions/${AZURE_SUBSCRIPTION_ID}/resourceGroups/${AZURE_RESOURCE_GROUP}/providers/Microsoft.ApiManagement/service/${AZURE_APIM_NAME}"
diagnostic_url="https://management.azure.com${service_id}/apis/flashcard-api/diagnostics/applicationinsights?api-version=2024-05-01"
logger_id="${service_id}/loggers/applicationinsights"

az rest \
  --method put \
  --url "$diagnostic_url" \
  --headers 'Content-Type=application/json' \
  --body "{
    \"properties\": {
      \"loggerId\": \"${logger_id}\",
      \"alwaysLog\": \"allErrors\",
      \"httpCorrelationProtocol\": \"W3C\",
      \"logClientIp\": false,
      \"sampling\": {
        \"samplingType\": \"fixed\",
        \"percentage\": 100
      },
      \"frontend\": {
        \"request\": { \"body\": { \"bytes\": 0 } },
        \"response\": { \"body\": { \"bytes\": 0 } }
      },
      \"backend\": {
        \"request\": { \"body\": { \"bytes\": 0 } },
        \"response\": { \"body\": { \"bytes\": 0 } }
      }
    }
  }"
