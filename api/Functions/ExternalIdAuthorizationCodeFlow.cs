using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Configurations;
using Microsoft.OpenApi.Models;

namespace FlashcardApi.Functions;

public sealed class ExternalIdAuthorizationCodeFlow : OpenApiOAuthSecurityFlows
{
    private const string UserFlow = "NetFlashcardSignUpSignIn";

    public ExternalIdAuthorizationCodeFlow()
    {
        const string endpointBase =
            "https://johnwenaus.ciamlogin.com/c36aa89c-d009-4c0f-9f3c-64f6bb3c5904/oauth2/v2.0";

        AuthorizationCode = new OpenApiOAuthFlow
        {
            AuthorizationUrl = new Uri($"{endpointBase}/authorize?p={UserFlow}"),
            TokenUrl = new Uri($"{endpointBase}/token?p={UserFlow}"),
            Scopes =
            {
                ["api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc/access_as_user"] =
                    "Access Flashcard API as a user"
            }
        };
    }
}
