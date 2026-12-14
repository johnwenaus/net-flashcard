# Infrastructure design

The subscription-scope deployment in `infra/main.bicep` creates one isolated resource group and infrastructure stack for the selected environment (`dev` or `prod`). Names include a deterministic suffix where global uniqueness is required.

<details>
<summary>Azure resources created by the Bicep deployment</summary>

### Resource group

- One resource group per environment: `net-flashcard-dev-rg` or `net-flashcard-prod-rg`.

### Storage

- One StorageV2 account using Standard LRS, HTTPS-only traffic, and shared-key access disabled.
- One private Blob Storage container, `function-packages`, for Flex Consumption deployment packages.
- One Azure Table Storage table, `Flashcards`, for collections and cards.
- Blob and Table service child resources required to provision the container and table.

### Function App and identity

- One Linux Flex Consumption hosting plan (`FC1`).
- One .NET 11 isolated-worker Function App.
- One user-assigned managed identity attached to the Function App and used for package deployment, host storage, Table Storage, and telemetry.
- Four Azure RBAC role assignments for that identity:
  - Storage Blob Data Owner on the storage account.
  - Storage Queue Data Contributor on the storage account.
  - Storage Table Data Contributor on the storage account.
  - Monitoring Metrics Publisher on the Application Insights component.
- Function App settings for the Functions runtime, identity-based storage access, the Table Storage endpoint and table name, and authenticated Application Insights telemetry.

### Monitoring

- One Log Analytics workspace. Retention is 30 days in dev and 90 days in prod by default.
- One workspace-based Application Insights component with local authentication disabled.

### API gateway

- One API Management service using the Consumption tier.

</details>

This deployment provisions infrastructure only. It does not publish the Function App code or import the OpenAPI definition into API Management; those are separate deployment steps.

## Azure container diagram

Each environment deploys the same isolated topology. The dashed connection shows the intended API route; the Bicep deployment provisions API Management but does not configure its API or Function App backend.

```mermaid
%%{init: {"flowchart": {"curve": "linear"}}}%%
flowchart TD
    client["API client [A]"]

    subgraph subscription[Azure subscription]
        subgraph rg["Resource group: net-flashcard-{dev|prod}-rg"]
            apim["API Management [B]"]
            plan["Functions hosting plan [H]<br/>Linux Flex Consumption (FC1)"]
            funcApp["Function App [C]"]
            identity["User-assigned managed identity [F]"]

            subgraph storage["StorageV2 account [D]<br/>HTTPS only; shared-key access disabled"]
                packages["Private Blob container [E]<br/>function-packages"]
                table["Table Storage [G]<br/>Flashcards"]
            end

            appinsights["Application Insights [I]<br/>workspace-based"]
            logs["Log Analytics workspace [J]"]
        end
    end

    client -->|"HTTPS API request"| apim
    apim -.->|"Backend/API configuration required separately"| funcApp
    plan --- funcApp
    funcApp -->|"Table data access via managed identity"| table
    funcApp -->|"Functions host storage via managed identity"| storage
    funcApp -->|"Authenticated telemetry"| appinsights
    appinsights --> logs
    funcApp -.->|"Deployment package; managed identity"| packages
    linkStyle 0 interpolate linear
    linkStyle 1 interpolate linear
    linkStyle 2 interpolate linear
    linkStyle 3 interpolate linear
    linkStyle 5 interpolate linear
    linkStyle 7 interpolate linear
```
