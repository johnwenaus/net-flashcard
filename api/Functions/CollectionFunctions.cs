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

public sealed class CollectionFunctions(IFlashcardRepository repository)
{
    [Function(nameof(ListCollections))]
    [OpenApiOperation(nameof(ListCollections), ["Collections"], Summary = "List collections")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCollection[]))]
    public async Task<IActionResult> ListCollections(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "collections")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        var collections = await repository.GetCollectionsAsync(cancellationToken);
        return new OkObjectResult(collections);
    }

    [Function(nameof(CreateCollection))]
    [OpenApiOperation(nameof(CreateCollection), ["Collections"], Summary = "Create a collection")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiRequestBody("application/json", typeof(CollectionRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.Created, "application/json", typeof(FlashcardCollection))]
    [OpenApiResponseWithoutBody(HttpStatusCode.BadRequest)]
    public async Task<IActionResult> CreateCollection(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "collections")] HttpRequest request,
        CancellationToken cancellationToken)
    {
        var (body, error) = await RequestBody.ReadAndValidateAsync<CollectionRequest>(request);
        if (error is not null)
        {
            return error;
        }

        var collection = await repository.CreateCollectionAsync(body!.Name!.Trim(), cancellationToken);
        return new CreatedResult($"/api/collections/{collection.Id}", collection);
    }

    [Function(nameof(GetCollection))]
    [OpenApiOperation(nameof(GetCollection), ["Collections"], Summary = "Get a collection")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCollection))]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetCollection(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "collections/{collectionId}")]
        HttpRequest request,
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (!RouteId.TryNormalize(collectionId, out var id))
        {
            return new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
        }

        var collection = await repository.GetCollectionAsync(id, cancellationToken);
        return collection is null ? new NotFoundResult() : new OkObjectResult(collection);
    }

    [Function(nameof(UpdateCollection))]
    [OpenApiOperation(nameof(UpdateCollection), ["Collections"], Summary = "Update a collection")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiRequestBody("application/json", typeof(CollectionRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(FlashcardCollection))]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> UpdateCollection(
        [HttpTrigger(AuthorizationLevel.Function, "put", Route = "collections/{collectionId}")]
        HttpRequest request,
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (!RouteId.TryNormalize(collectionId, out var id))
        {
            return new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
        }

        var (body, error) = await RequestBody.ReadAndValidateAsync<CollectionRequest>(request);
        if (error is not null)
        {
            return error;
        }

        var collection = await repository.UpdateCollectionAsync(id, body!.Name!.Trim(), cancellationToken);
        return collection is null ? new NotFoundResult() : new OkObjectResult(collection);
    }

    [Function(nameof(DeleteCollection))]
    [OpenApiOperation(nameof(DeleteCollection), ["Collections"], Summary = "Delete a collection")]
    [OpenApiSecurity("externalId", SecuritySchemeType.OAuth2, Flows = typeof(ExternalIdAuthorizationCodeFlow))]
    [OpenApiParameter("collectionId", Type = typeof(string), Required = true)]
    [OpenApiResponseWithoutBody(HttpStatusCode.NoContent)]
    [OpenApiResponseWithoutBody(HttpStatusCode.NotFound)]
    public async Task<IActionResult> DeleteCollection(
        [HttpTrigger(AuthorizationLevel.Function, "delete", Route = "collections/{collectionId}")]
        HttpRequest request,
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (!RouteId.TryNormalize(collectionId, out var id))
        {
            return new BadRequestObjectResult(new { error = "Collection ID must be a GUID." });
        }

        return await repository.DeleteCollectionAsync(id, cancellationToken)
            ? new NoContentResult()
            : new NotFoundResult();
    }
}
