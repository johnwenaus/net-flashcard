#!/usr/bin/env bash
set -euo pipefail

: "${AZURE_SUBSCRIPTION_ID:?AZURE_SUBSCRIPTION_ID is required}"
: "${AZURE_RESOURCE_GROUP:?AZURE_RESOURCE_GROUP is required}"
: "${AZURE_APIM_NAME:?AZURE_APIM_NAME is required}"
: "${AZURE_FUNCTIONAPP_NAME:?AZURE_FUNCTIONAPP_NAME is required}"
: "${AZURE_FUNCTIONAPP_URL:?AZURE_FUNCTIONAPP_URL is required}"
: "${EXTERNAL_ID_OPENID_CONFIG_URL:?EXTERNAL_ID_OPENID_CONFIG_URL is required}"
: "${API_CLIENT_ID:?API_CLIENT_ID is required}"
: "${API_AUDIENCE:?API_AUDIENCE is required}"
: "${API_SCOPE:?API_SCOPE is required}"

key_name="apim"
named_value_id="flashcard-function-key"

function_key="$(openssl rand -hex 32)"

az functionapp keys set \
  --resource-group "$AZURE_RESOURCE_GROUP" \
  --name "$AZURE_FUNCTIONAPP_NAME" \
  --key-type functionKeys \
  --key-name "$key_name" \
  --key-value "$function_key" \
  --only-show-errors >/dev/null

if az apim nv show \
  --resource-group "$AZURE_RESOURCE_GROUP" \
  --service-name "$AZURE_APIM_NAME" \
  --named-value-id "$named_value_id" \
  --only-show-errors >/dev/null 2>&1; then
  az apim nv update \
    --resource-group "$AZURE_RESOURCE_GROUP" \
    --service-name "$AZURE_APIM_NAME" \
    --named-value-id "$named_value_id" \
    --secret true \
    --value "$function_key" \
    --only-show-errors >/dev/null
else
  az apim nv create \
    --resource-group "$AZURE_RESOURCE_GROUP" \
    --service-name "$AZURE_APIM_NAME" \
    --named-value-id "$named_value_id" \
    --display-name "Flashcard Function Key" \
    --secret true \
    --value "$function_key" \
    --only-show-errors >/dev/null
fi

policy_file="$(mktemp)"
trap 'rm -f "$policy_file"' EXIT

cat >"$policy_file" <<XML
<policies>
  <inbound>
    <base />
    <cors allow-credentials="false" terminate-unmatched-request="true">
      <allowed-origins>
        <origin>${AZURE_FUNCTIONAPP_URL}</origin>
        <origin>http://localhost:7071</origin>
        <origin>http://localhost:7072</origin>
      </allowed-origins>
      <allowed-methods preflight-result-max-age="300">
        <method>GET</method>
        <method>POST</method>
        <method>PUT</method>
        <method>DELETE</method>
      </allowed-methods>
      <allowed-headers>
        <header>authorization</header>
        <header>content-type</header>
        <header>accept</header>
      </allowed-headers>
    </cors>
    <validate-jwt header-name="Authorization" require-scheme="Bearer" require-expiration-time="true" require-signed-tokens="true" failed-validation-httpcode="401" failed-validation-error-message="Unauthorized">
      <openid-config url="${EXTERNAL_ID_OPENID_CONFIG_URL}" />
      <audiences>
        <audience>${API_AUDIENCE}</audience>
        <audience>${API_CLIENT_ID}</audience>
      </audiences>
      <required-claims>
        <claim name="scp" match="any">
          <value>${API_SCOPE}</value>
        </claim>
      </required-claims>
    </validate-jwt>
    <set-header name="x-functions-key" exists-action="override">
      <value>{{flashcard-function-key}}</value>
    </set-header>
  </inbound>
  <backend>
    <base />
  </backend>
  <outbound>
    <base />
  </outbound>
  <on-error>
    <base />
  </on-error>
</policies>
XML

service_id="/subscriptions/${AZURE_SUBSCRIPTION_ID}/resourceGroups/${AZURE_RESOURCE_GROUP}/providers/Microsoft.ApiManagement/service/${AZURE_APIM_NAME}"
policy_url="https://management.azure.com${service_id}/apis/flashcard-api/policies/policy?api-version=2024-05-01"
policy_value="$(cat "$policy_file")"

az rest \
  --method put \
  --url "$policy_url" \
  --headers 'Content-Type=application/json' \
  --body "$(python3 -c 'import json,sys; print(json.dumps({"properties":{"format":"xml","value":sys.stdin.read()}}))' <<<"$policy_value")"
