# API Management caller authentication plan

The API Management gateway is publicly reachable. A Function key protects the
backend from direct calls, but does not authenticate callers at the gateway.
For the planned login and registration frontend, users are the callers: use
Microsoft Entra External ID for customer sign-up/sign-in and delegated
permissions. This is a user sign-in flow, not machine-to-machine
authentication. Add token validation in API Management as a separate layer.

## Implementation plan

1. **Create the customer identity setup.** Create an Entra External ID tenant
   and configure a customer sign-up/sign-in user flow. Choose the permitted
   sign-up methods and branding.
2. **Register the API and expose a delegated scope.** For example,
   `access_as_user`. Record the tenant-specific issuer and API audience; no
   app-only role or client secret is needed for this user sign-in flow.
3. **Register the frontend as a public client.** Configure its redirect URI,
   grant it the API scope, and use authorization code with PKCE through MSAL.
   The frontend requests an API access token and sends it to the APIM gateway
   as a bearer token. Never use an ID token as the API credential or embed a
   client secret in the frontend.
4. **Enforce tokens in APIM.** The dev deployment workflow now applies an
   inbound `validate-jwt` policy that checks the External ID OpenID metadata,
   API audience, and required delegated scope. It keeps the Function-key
   policy for APIM-to-Function requests, enables Swagger-origin CORS, and sets
   the OpenAPI server to the APIM gateway. Merge/push the changes to `main` to
   deploy them. Leave health and API documentation public if desired.
5. **Decide data ownership.** APIM authentication only gates access to the API;
   it does not isolate one user's collections from another's. If collections
   are private, validate the user token in the Function API too, associate
   records with a stable user identifier, and enforce ownership on every
   operation.
6. **Make deployment repeatable and enable production last.** Apply the APIM
   policy through the deployment workflow or infrastructure code. Test that
   missing, invalid, wrong-audience, and wrong-scope tokens are rejected, and
   that valid tokens work. Deploy and review production infrastructure,
   configure its GitHub OIDC identity and environment values, then enable the
   manual production gate.

## Manual steps

- Create an [Entra External ID customer tenant](https://learn.microsoft.com/en-us/entra/external-id/customers/overview-customers-ciam)
  in the [Microsoft Entra admin center](https://entra.microsoft.com/):
  - Sign in with an account that has at least the
    [Tenant Creator role](https://learn.microsoft.com/en-us/entra/identity/role-based-access-control/permissions-reference#tenant-creator)
    on an Azure subscription or resource group. Have an Azure subscription
    available unless you are creating a trial tenant.
  - Go to **Entra ID** > **Overview** > **Manage tenants**, select **Create**,
    choose **External**, then select **Continue**.
  - Choose the 30-day trial option for evaluation, or choose **Use Azure
    Subscription** for an ongoing tenant. For the subscription option, select
    an Azure subscription and resource group (or create one).
  - Enter a tenant name and domain, then choose the country/region carefully:
    it can't be changed later. Select **Review + Create**, then **Create**.
    Tenant creation can take up to 30 minutes.
  - Open the [Microsoft Entra admin center](https://entra.microsoft.com/).
    Select the **Settings** gear in the top bar, then **Directories +
    subscriptions**, and select **Switch** beside the newly created tenant.
    This settings page does not contain **Tenant overview**. After switching,
    open **Entra ID** > **Overview** (or **Tenant overview** in Quick
    navigation) and record the tenant ID and primary domain for the API
    registration and APIM policy. If the new tenant is not listed, verify its
    creation under **Manage tenants**. See Microsoft's
    [portal walkthrough](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-create-external-tenant-portal)
    if the UI differs.
  - Values currently identified:
    - Tenant ID: `c36aa89c-d009-4c0f-9f3c-64f6bb3c5904`
    - Primary domain: `johnwenaus.onmicrosoft.com`
    - Confirm these belong to the External customer tenant before using them;
      the directory switcher alone does not show the tenant type. These are
      public identifiers, not secrets.
- You do not need an app registration just to create a user flow. To sign in
  users and obtain API tokens, the flow must be attached to a client app. Since
  Swagger will be used for testing, create the Swagger test client below; a
  production frontend can wait.
- Configure a
  [customer sign-up/sign-in user flow](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-user-flow-sign-up-sign-in-customers)
  in the new tenant:
  - In the [Microsoft Entra admin center](https://entra.microsoft.com/), switch
    to the External tenant, then go to **Entra ID** > **External Identities** >
    **User flows**.
  - If the page title is **Portal settings | Directories + subscriptions**,
    you are still in the directory switcher; close it after switching and
    navigate to **User flows**. If **External Identities** is missing, verify
    that the selected directory is the External customer tenant.
  - Select **New user flow** (some portal versions show **New Signup Flow**)
    and use the name `NetFlashcardSignUpSignIn`.
  - Under **Signup access**, leave **Enable self-service signup** checked to
    let users register themselves. If disabled, users can sign up only by
    invitation.
  - Under **Account types** > **Local account type**, select **Email one-time
    passcode** for passwordless email sign-up/sign-in. This is the selected
    method for this project; users receive a one-time code by email when they
    sign in. This replaces the older instruction to choose **Identity
    providers** > **Email Accounts** and then select an email method; in the
    current portal, select **Email one-time passcode** directly.
  - Leave **Federated signup** unconfigured unless you want to add social or
    other external identity providers.
  - Select only the attributes you need to collect during registration, then
    select **Create**.
  - After registering a client app, open the flow's **Applications** section
    and add that app. For now, this can be a Swagger test client; a production
    frontend is not required. The client app—not the API registration—is
    attached to the sign-in flow. Each app can be assigned only one user flow.
    See Microsoft's
    [add an application to a user flow](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-user-flow-add-application)
    instructions.
- Register the API in the External tenant and expose a delegated scope. This
  API registration is separate from `NetFlashcardSwaggerTest`:
  - In the [Microsoft Entra admin center](https://entra.microsoft.com/), switch
    to the External tenant and go to **Entra ID** > **App registrations** >
    **New registration**.
  - Name it `NetFlashcardApi`. If prompted, choose **Single tenant only**.
    Leave the redirect URI blank because this registration represents the API,
    not an interactive client. Select **Register**.
  - Its **Application (client) ID** is
    `dbca7872-1570-4e0b-82a0-4cf3fe57e1bc`. This is a public identifier, not a
    secret.
  - On the API registration page, open **Expose an API**. Select **Add** beside
    **Application ID URI** and save the default value, typically
    `api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc`. If you chose a different URI,
    use that instead in the scope string.
  - Select **Add a scope** and enter:
    - **Scope name:** `access_as_user`
    - **Who can consent:** **Admins only**
    - **Admin consent display name:** `Access Flashcard API as a user`
    - **Admin consent description:** `Allow the app to access the Flashcard API
      on behalf of the signed-in user.`
    - **State:** **Enabled**
  - Select **Add scope** once to create `access_as_user`. Its full scope
    identifier (not a second scope to create) is
    `api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc/access_as_user` if you kept the
    default Application ID URI. Otherwise, append `/access_as_user` to the
    Application ID URI you selected. If `access_as_user` already appears in
    the scope list, don't add it again; use its full identifier.
  - Later, grant this delegated scope to `NetFlashcardSwaggerTest` using the
    **API permissions** steps below. See Microsoft's
    [Expose a web API](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-expose-web-apis)
    walkthrough.
- Register a public client app for Swagger testing; a production frontend is
  not required:
  - In the [Microsoft Entra admin center](https://entra.microsoft.com/), switch
    to the External tenant and go to **Entra ID** > **App registrations** >
    **New registration**.
  - Name it `NetFlashcardSwaggerTest`. If prompted for supported account types,
    choose **Single tenant only**, then select **Register**.
  - The Swagger test client's **Application (client) ID** is
    `e4e60f32-0a4b-4584-80d2-a7057a8d1ab6`. This is a public identifier, not a
    secret.
  - Do not create a client secret. When Swagger OAuth is configured, add a
    **Single-page application (SPA)** platform with the exact redirect URI
    exposed by that Swagger UI. Don't guess the URI or configure it until the
    Swagger OAuth integration is in place.
  - Use authorization code with PKCE:
    [OAuth authorization-code flow](https://learn.microsoft.com/entra/identity-platform/v2-oauth2-auth-code-flow).
- Grant the API scope to `NetFlashcardSwaggerTest`:
  - In the External tenant, go to **Entra ID** > **App registrations** >
    **NetFlashcardSwaggerTest** > **API permissions**.
  - Select **Add a permission** > **My APIs** (the portal may label this
    **APIs my organization uses**) > **NetFlashcardApi** > **Delegated
    permissions**.
  - Select **access_as_user**, then select **Add permissions**.
  - Because this scope is configured for **Admins only** consent, select
    **Grant admin consent for [tenant]** and confirm. You need an appropriate
    Entra administrator role, such as
    [Cloud Application Administrator](https://learn.microsoft.com/en-us/entra/identity/role-based-access-control/permissions-reference#cloud-application-administrator);
    Azure subscription Owner alone may not grant directory consent
    permissions.
  - Confirm `access_as_user` appears in **Configured permissions** with status
    **Granted for [tenant]**. If `NetFlashcardApi` isn't listed under **My
    APIs**, confirm both registrations are in the same External tenant and
    that `access_as_user` is enabled under **Expose an API**. Also make sure
    you are an owner of both app registrations: open each app's **Owners**
    page and add your account if needed, then refresh **My APIs**.
  - Ensure `NetFlashcardSwaggerTest` is also added to the user flow's
    **Applications** list as described above.
- Configure Swagger OAuth if you want Swagger itself to sign users in and
  acquire tokens. This is not needed just to create the user flow or app
  registration, but it is needed for interactive Swagger testing:
  - **Confirm the prerequisites.** `NetFlashcardApi` must expose the enabled
    delegated scope `access_as_user`, and
    `NetFlashcardSwaggerTest` must have that permission granted. With the
    default Application ID URI, the full scope is
    `api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc/access_as_user`.
  - **OpenAPI OAuth security scheme (implemented).** The collection and card
    CRUD methods now have the Functions OpenAPI `[OpenApiSecurity]` attribute
    using scheme name `externalId`. The referenced
    `ExternalIdAuthorizationCodeFlow` class uses the External tenant's
    authorization-code endpoints and the `access_as_user` scope. The attribute
    documents the OAuth requirement in OpenAPI; it does not validate tokens at
    runtime. The Function triggers still use `AuthorizationLevel.Function`.
    If the tenant, user-flow name, or API Application ID URI changes, update
    the flow class accordingly. The attribute shape is:

    ```csharp
    [OpenApiSecurity(
        "externalId",
        SecuritySchemeType.OAuth2,
        Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    ```

    `ExternalIdAuthorizationCodeFlow` derives from
    `OpenApiOAuthSecurityFlows` in
    `Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Configurations` and sets
    its `AuthorizationCode` flow:

    ```csharp
    public sealed class ExternalIdAuthorizationCodeFlow : OpenApiOAuthSecurityFlows
    {
        public ExternalIdAuthorizationCodeFlow()
        {
            this.AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri(
                    "https://johnwenaus.ciamlogin.com/c36aa89c-d009-4c0f-9f3c-64f6bb3c5904/oauth2/v2.0/authorize?p=NetFlashcardSignUpSignIn"),
                TokenUrl = new Uri(
                    "https://johnwenaus.ciamlogin.com/c36aa89c-d009-4c0f-9f3c-64f6bb3c5904/oauth2/v2.0/token?p=NetFlashcardSignUpSignIn"),
                Scopes =
                {
                    {
                        "api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc/access_as_user",
                        "Access Flashcard API as a user"
                    }
                }
            };
        }
    }
    ```

    These endpoints match the External tenant's OIDC discovery metadata for
    `NetFlashcardSignUpSignIn`; don't substitute workforce
    `login.microsoftonline.com` endpoints. If the API's Application ID URI
    isn't the default, replace the scope string too.
  - **Configure Swagger UI as a public OAuth client (code implemented).**
    [Program.cs](../api/Program.cs) registers the embedded
    [swagger-oauth.js](../api/swagger-oauth.js) with the Functions OpenAPI UI.
    It configures client ID
    `e4e60f32-0a4b-4584-80d2-a7057a8d1ab6`, the full delegated API scope, and
    authorization code with PKCE (`usePkceWithAuthorizationCodeGrant: true`).
    No client secret is configured. The local Swagger UI smoke test showed the
    authorization-code/PKCE scheme and confirmed its callback endpoint is
    reachable. It also sets the OAuth callback to the Functions OpenAPI
    redirect endpoint.
  - **Register the callback URI in Entra (manual).** In the
    [Microsoft Entra admin center](https://entra.microsoft.com/), go to
    **App registrations** > **NetFlashcardSwaggerTest** >
    **Authentication** > **Add a platform** > **Single-page application**.
    Add this exact development redirect URI and save:
    `https://net-flashcard-dev-func-hpwk6dq6mt5bg.azurewebsites.net/api/oauth2-redirect.html`.
    If testing locally, also add
    `http://localhost:7071/api/oauth2-redirect.html`. Redeploy the updated
    Function App before using the development URL. Do not create a client
    secret; if Swagger UI displays an empty `client_secret` field, leave it
    blank. See Microsoft's
    [redirect URI registration instructions](https://learn.microsoft.com/en-us/entra/identity-platform/how-to-add-redirect-uri).
    If the API permission is not already granted, confirm
    `NetFlashcardSwaggerTest` has the `NetFlashcardApi` delegated
    `access_as_user` permission and grant consent.
  - **Send test calls through APIM.** The deployment sets `APIM_GATEWAY_URL`
    and the OpenAPI server to
    `https://net-flashcard-dev-apim-hpwk6dq6mt5bg.azure-api.net/api`; the
    workflow also applies CORS and `validate-jwt`, then verifies unauthenticated
    gateway calls return 401. Open Swagger UI from the Function App at
    `https://net-flashcard-dev-func-hpwk6dq6mt5bg.azurewebsites.net/api/swagger/ui`;
    Swagger fetches its definition from the same Function App's
    `/api/swagger.json`. The definition's server setting routes **Try it out**
    calls through APIM. APIM does not host the Swagger definition, so
    `https://net-flashcard-dev-apim-hpwk6dq6mt5bg.azure-api.net/api/swagger.json`
    returns 404. After deploying, check Swagger's **Request URL** starts with
    the APIM URL, not the Function App URL. The policy checks the External ID
    discovery document, both the API App ID URI and client ID as accepted
    audiences, and the `access_as_user` scope. It separately adds the backend
    Function key.
  - **Verify the flow.** Open Swagger UI, select **Authorize**, leave
    `client_secret` blank, and select **Authorize** in the dialog. With the
    email one-time-passcode sign-up/sign-in flow, the first hosted page may be
    titled **Sign in** and show only an email field; a separate sign-up link
    isn't always shown. To create a new account, enter an email not already in
    the tenant, select **Next**, and follow the email-code prompts. If a new
    email can't proceed, confirm this is a sign-up/sign-in flow and
    `NetFlashcardSwaggerTest` is listed under the flow's **Applications**
    ([application association steps](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-user-flow-add-application)).
    Then test an API operation. Confirm missing/invalid tokens are rejected
    by APIM and a valid token with the required scope succeeds.
  - **Switch Swagger users.** Swagger's **Logout** clears its local token but
    doesn't end the Entra External ID browser session. Swagger now sends
    `prompt=login` when starting authorization, which prompts for credentials
    again; enter the other user's email and complete its one-time passcode.
    This prompt is limited to Swagger and doesn't affect native app sign-in.
- **PKCE compatibility check:** the current
  `Microsoft.Azure.Functions.Worker.Extensions.OpenApi` package is version
  `1.6.0`. The code enables PKCE in its bundled Swagger UI, but the extension's
  OAuth guide documents a limitation for the authorization-code flow. Verify
  the sign-in flow end-to-end before relying on it. Do not use the implicit
  flow as a workaround; if PKCE fails, use a separate Swagger UI that supports
  it. See the extension's
  [OAuth guide](https://github.com/Azure/azure-functions-openapi-extension/blob/main/docs/openapi-auth.md)
  and [worker documentation](https://github.com/Azure/azure-functions-openapi-extension/blob/main/docs/openapi-out-of-proc.md).
- If the app is only for employees or members of your organization, use the
  workforce Entra tenant instead of External ID. Use app-only roles only if
  adding a separate service-to-service caller.
- When production is ready, configure the GitHub OIDC identity and production
  environment values:
  [GitHub OIDC with Azure](https://learn.microsoft.com/azure/developer/github/connect-from-azure-openid-connect) ·
  [GitHub deployment environments](https://docs.github.com/en/actions/managing-workflow-runs-and-deployments/managing-deployments/managing-environments-for-deployment).
  Also set the `prod` environment variables `EXTERNAL_ID_OPENID_CONFIG_URL`,
  `API_CLIENT_ID`, `API_AUDIENCE`, and `API_SCOPE` before enabling
  `PROD_READY`.
  Keep `PROD_READY` false until the infrastructure, identity, and auth policy
  are verified.

## Project references

- [API Management Bicep module](../infra/modules/api-management.bicep)
- [APIM JWT, CORS, and Function-key policy script](../scripts/configure-apim-function-security.sh)
- [Deployment workflow](../.github/workflows/ci-cd.yml)
- [Azure deployment and security notes](../README.md)

## APIM policy reference

[Validate JWT policy](https://learn.microsoft.com/azure/api-management/validate-jwt-policy)
