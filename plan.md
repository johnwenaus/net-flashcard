I want to create a flashcard API similar to `../api-flashcard`, but use Azure to demonstrate C#/.NET, Azure Functions, API Management and infrastructure-as-code skills.

# Tech stack

- C#/.NET 11
- Azure Functions (isolated worker)
- Azure API Management
- Azure Table Storage
- Bicep
- Swagger/OpenAPI

<details>
<summary><strong>Architecture</strong></summary>

```text
Client
  -> Azure API Management
  -> Azure Functions
  -> Azure Table Storage
```

Use Application Insights for telemetry and a managed identity instead of storage connection strings where possible.

</details>

<details>
<summary><strong>Release 1: Public, unauthenticated full CRUD</strong></summary>

| Method | Path | Purpose |
| --- | --- | --- |
| `GET/POST` | `/api/collections` | List or create collections |
| `GET/PUT/DELETE` | `/api/collections/{collectionId}` | Manage one collection |
| `GET/POST` | `/api/collections/{collectionId}/cards` | List or create cards |
| `GET/PUT/DELETE` | `/api/collections/{collectionId}/cards/{cardId}` | Manage one card |
| `GET` | `/api/health` | Health check |
| `GET` | `/api/swagger/ui` | Swagger UI |
| `GET` | `/api/openapi/v3.json` | OpenAPI document |

A collection contains an ID and name. A card contains an ID, collection ID, front, back, optional hint and tags.

</details>

<details open>
<summary><strong>Implementation</strong></summary>

1. Create a .NET 11 solution at the repository root and an isolated Azure Functions API project under `api/`. Reserve `frontend/` for a future frontend project.
2. Add Swagger/OpenAPI and Swagger UI.
3. Configure Azurite for local Table Storage development. (Complete)
4. Implement collection and card models, validation and CRUD functions. (Complete)
5. Add an `IFlashcardRepository` and Azure Table Storage implementation. (Complete)
6. Add unit tests and integration tests. (Complete)
7. Create Bicep modules for storage, Function App, API Management and monitoring. (Complete)
8. Deploy infrastructure and the application to Azure. (Complete)
9. Import the OpenAPI document into API Management. (Complete)
10. Add GitHub Actions for build, test and deployment. (Dev complete; prod job gated pending infrastructure/authentication; required-reviewer protection needs a GitHub plan upgrade)

</details>

<details>
<summary><strong>Azure resources</strong></summary>

- Resource group
- Storage account and Table Storage
- Function App and hosting plan
- API Management Consumption tier
- Application Insights and Log Analytics
- Managed identity

Keep separate `dev` and `prod` Bicep parameters.

</details>

<details>
<summary><strong>Testing</strong></summary>

Test CRUD lifecycles, validation, missing resources, duplicate IDs, collection/card ownership and Swagger availability. Run integration tests against Azurite.

</details>

<details>
<summary><strong>Deployment</strong></summary>

```sh
dotnet build
dotnet test
az deployment sub create \
  --location australiaeast \
  --template-file infra/main.bicep \
  --parameters infra/parameters/prod.bicepparam
```

Production deployment should require approval and run health and CRUD smoke tests.

</details>

<details>
<summary><strong>Release 2: Authentication</strong></summary>

Add Microsoft Entra ID authentication at API Management:

- Keep health and demo reads public if desired.
- Require bearer tokens for create, update and delete operations.
- Use JWT validation, scopes or roles.
- Restrict direct Function App access.
- Store secrets in Azure Key Vault.

</details>

<details>
<summary><strong>Done</strong></summary>

- CRUD works through API Management.
- Swagger documents every route.
- Unit and integration tests pass.
- Bicep recreates the Azure environment.
- Application Insights captures requests and failures.
- README documents local setup and deployed URLs.

</details>
