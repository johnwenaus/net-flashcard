using FlashcardApi.Models;
using FlashcardApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.OpenApi.Models;
using System.Net;

namespace FlashcardApi.Functions;

public sealed class CardFunctions(IFlashcardRepository repository)
{
    [Function(nameof(ListCards))]
    [OpenApiOperation(nameof(ListCards), ["Cards"], Summary = "List cards")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCard[]))]
    public async Task<IActionResult> ListCards(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "get",
            Route = "collections/{collectionId}/cards")]
        HttpRequest request,
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (!RouteId.TryNormalize(collectionId, out var collectionKey))
        {
            return new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
        }

        var cards = await repository.GetCardsAsync(collectionKey, cancellationToken);
        return cards is null ? new NotFoundResult() : new OkObjectResult(cards);
    }

    [Function(nameof(CreateCard))]
    [OpenApiOperation(nameof(CreateCard), ["Cards"], Summary = "Create a card")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiRequestBody("application/json", typeof(CardRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.Created, "application/json", typeof(FlashcardCard))]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> CreateCard(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "post",
            Route = "collections/{collectionId}/cards")]
        HttpRequest request,
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (!RouteId.TryNormalize(collectionId, out var collectionKey))
        {
            return new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
        }

        var (body, error) = await RequestBody.ReadAndValidateAsync<CardRequest>(request);
        if (error is not null)
        {
            return error;
        }

        var card = await repository.CreateCardAsync(collectionKey, body!, cancellationToken);
        return card is null
            ? new NotFoundResult()
            : new CreatedResult($"/api/collections/{collectionKey}/cards/{card.Id}", card);
    }

    [Function(nameof(GetCard))]
    [OpenApiOperation(nameof(GetCard), ["Cards"], Summary = "Get a card")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiParameter("cardId", Type = typeof(string), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCard))]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetCard(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "get",
            Route = "collections/{collectionId}/cards/{cardId}")]
        HttpRequest request,
        string collectionId,
        string cardId,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeIds(collectionId, cardId, out var collectionKey, out var cardKey, out var error))
        {
            return error!;
        }

        var card = await repository.GetCardAsync(collectionKey, cardKey, cancellationToken);
        return card is null ? new NotFoundResult() : new OkObjectResult(card);
    }

    [Function(nameof(UpdateCard))]
    [OpenApiOperation(nameof(UpdateCard), ["Cards"], Summary = "Update a card")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiParameter("cardId", Type = typeof(string), Required = true)]
    [OpenApiRequestBody("application/json", typeof(CardRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCard))]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> UpdateCard(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "put",
            Route = "collections/{collectionId}/cards/{cardId}")]
        HttpRequest request,
        string collectionId,
        string cardId,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeIds(collectionId, cardId, out var collectionKey, out var cardKey, out var error))
        {
            return error!;
        }

        var (body, validationError) = await RequestBody.ReadAndValidateAsync<CardRequest>(request);
        if (validationError is not null)
        {
            return validationError;
        }

        var card = await repository.UpdateCardAsync(collectionKey, cardKey, body!, cancellationToken);
        return card is null ? new NotFoundResult() : new OkObjectResult(card);
    }

    [Function(nameof(DeleteCard))]
    [OpenApiOperation(nameof(DeleteCard), ["Cards"], Summary = "Delete a card")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiParameter("cardId", Type = typeof(string), Required = true)]
    [OpenApiResponseWithoutBody(HttpStatusCode.NoContent)]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> DeleteCard(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "delete",
            Route = "collections/{collectionId}/cards/{cardId}")]
        HttpRequest request,
        string collectionId,
        string cardId,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeIds(collectionId, cardId, out var collectionKey, out var cardKey, out var error))
        {
            return error!;
        }

        return await repository.DeleteCardAsync(collectionKey, cardKey, cancellationToken)
            ? new NoContentResult()
            : new NotFoundResult();
    }

    private static bool TryNormalizeIds(
        string collectionId,
        string cardId,
        out string collectionKey,
        out string cardKey,
        out IActionResult? error)
    {
        if (!RouteId.TryNormalize(collectionId, out collectionKey))
        {
            cardKey = string.Empty;
            error = new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
            return false;
        }

        if (!RouteId.TryNormalize(cardId, out cardKey))
        {
            error = new BadRequestObjectResult(new { error = "Card ID must be a GUID." });
            return false;
        }

        error = null;
        return true;
    }
}
