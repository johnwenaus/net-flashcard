using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Data.Tables;
using FlashcardApi.Models;

namespace FlashcardApi.Services;

public sealed class TableFlashcardRepository : IFlashcardRepository
{
    private const string CollectionsPartitionKey = "collections";
    private readonly TableClient _table;
    private readonly Lazy<Task> _initialization;

    public TableFlashcardRepository(IConfiguration configuration)
    {
        var tableName = configuration["TableStorageTableName"]
            ?? throw new InvalidOperationException("TableStorageTableName is not configured.");

        var tableUriSetting = configuration["TableStorageUri"];
        if (tableUriSetting is not null)
        {
            if (!Uri.TryCreate(tableUriSetting, UriKind.Absolute, out var tableUri)
                || tableUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("TableStorageUri must be an absolute HTTPS URI.");
            }

            _table = new TableClient(tableUri, tableName, new DefaultAzureCredential());
        }
        else
        {
            var connectionString = configuration["TableStorageConnectionString"]
                ?? throw new InvalidOperationException(
                    "Configure either TableStorageUri or TableStorageConnectionString.");
            _table = new TableClient(connectionString, tableName);
        }

        _initialization = new Lazy<Task>(() => _table.CreateIfNotExistsAsync());
    }

    public async Task<IReadOnlyList<FlashcardCollection>> GetCollectionsAsync(
        CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync();
        var collections = new List<FlashcardCollection>();
        var filter = TableClient.CreateQueryFilter($"PartitionKey eq {CollectionsPartitionKey}");

        await foreach (var entity in _table.QueryAsync<TableEntity>(
                           filter: filter,
                           cancellationToken: cancellationToken))
        {
            collections.Add(ToCollection(entity));
        }

        return collections.OrderBy(collection => collection.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<FlashcardCollection?> GetCollectionAsync(
        string collectionId,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(CollectionsPartitionKey, collectionId, cancellationToken);
        return entity is null ? null : ToCollection(entity);
    }

    public async Task<FlashcardCollection> CreateCollectionAsync(
        string name,
        CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync();
        var entity = new TableEntity(CollectionsPartitionKey, Guid.NewGuid().ToString("N"))
        {
            ["Name"] = name.Trim()
        };
        await _table.AddEntityAsync(entity, cancellationToken);
        return ToCollection(entity);
    }

    public async Task<FlashcardCollection?> UpdateCollectionAsync(
        string collectionId,
        string name,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(CollectionsPartitionKey, collectionId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity["Name"] = name.Trim();
        await _table.UpdateEntityAsync(entity, ETag.All, TableUpdateMode.Replace, cancellationToken);
        return ToCollection(entity);
    }

    public async Task<bool> DeleteCollectionAsync(
        string collectionId,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(CollectionsPartitionKey, collectionId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        var cardsPartitionKey = GetCardsPartitionKey(collectionId);
        var filter = TableClient.CreateQueryFilter($"PartitionKey eq {cardsPartitionKey}");
        await foreach (var card in _table.QueryAsync<TableEntity>(
                           filter: filter,
                           cancellationToken: cancellationToken))
        {
            await _table.DeleteEntityAsync(
                card.PartitionKey,
                card.RowKey,
                ETag.All,
                cancellationToken);
        }

        await _table.DeleteEntityAsync(
            CollectionsPartitionKey,
            collectionId,
            ETag.All,
            cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<FlashcardCard>?> GetCardsAsync(
        string collectionId,
        CancellationToken cancellationToken)
    {
        if (await GetEntityAsync(CollectionsPartitionKey, collectionId, cancellationToken) is null)
        {
            return null;
        }

        var cards = new List<FlashcardCard>();
        var filter = TableClient.CreateQueryFilter($"PartitionKey eq {GetCardsPartitionKey(collectionId)}");
        await foreach (var entity in _table.QueryAsync<TableEntity>(
                           filter: filter,
                           cancellationToken: cancellationToken))
        {
            cards.Add(ToCard(entity));
        }

        return cards.OrderBy(card => card.Front, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<FlashcardCard?> GetCardAsync(
        string collectionId,
        string cardId,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(GetCardsPartitionKey(collectionId), cardId, cancellationToken);
        return entity is null ? null : ToCard(entity);
    }

    public async Task<FlashcardCard?> CreateCardAsync(
        string collectionId,
        CardRequest request,
        CancellationToken cancellationToken)
    {
        if (await GetEntityAsync(CollectionsPartitionKey, collectionId, cancellationToken) is null)
        {
            return null;
        }

        var entity = ToEntity(collectionId, Guid.NewGuid().ToString("N"), request);
        await _table.AddEntityAsync(entity, cancellationToken);
        return ToCard(entity);
    }

    public async Task<FlashcardCard?> UpdateCardAsync(
        string collectionId,
        string cardId,
        CardRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(GetCardsPartitionKey(collectionId), cardId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var updatedEntity = ToEntity(collectionId, cardId, request);
        await _table.UpdateEntityAsync(updatedEntity, ETag.All, TableUpdateMode.Replace, cancellationToken);
        return ToCard(updatedEntity);
    }

    public async Task<bool> DeleteCardAsync(
        string collectionId,
        string cardId,
        CancellationToken cancellationToken)
    {
        var entity = await GetEntityAsync(GetCardsPartitionKey(collectionId), cardId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        await _table.DeleteEntityAsync(
            entity.PartitionKey,
            entity.RowKey,
            ETag.All,
            cancellationToken);
        return true;
    }

    private async Task<TableEntity?> GetEntityAsync(
        string partitionKey,
        string rowKey,
        CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync();
        var response = await _table.GetEntityIfExistsAsync<TableEntity>(
            partitionKey,
            rowKey,
            cancellationToken: cancellationToken);
        return response.HasValue ? response.Value : null;
    }

    private Task EnsureInitializedAsync() => _initialization.Value;

    private static TableEntity ToEntity(string collectionId, string cardId, CardRequest request) =>
        new(GetCardsPartitionKey(collectionId), cardId)
        {
            ["Front"] = request.Front!.Trim(),
            ["Back"] = request.Back!.Trim(),
            ["Hint"] = request.Hint?.Trim() ?? string.Empty,
            ["Tags"] = JsonSerializer.Serialize(
                request.Tags?.Select(tag => tag.Trim()).ToArray() ?? [])
        };

    private static FlashcardCollection ToCollection(TableEntity entity) =>
        new(entity.RowKey, GetString(entity, "Name"));

    private static FlashcardCard ToCard(TableEntity entity)
    {
        var collectionId = entity.PartitionKey["collection:".Length..];
        var tagsJson = GetString(entity, "Tags");
        var tags = JsonSerializer.Deserialize<string[]>(tagsJson)
            ?? throw new InvalidOperationException($"Card '{entity.RowKey}' has invalid tag data.");
        var hint = GetString(entity, "Hint");

        return new FlashcardCard(
            entity.RowKey,
            collectionId,
            GetString(entity, "Front"),
            GetString(entity, "Back"),
            string.IsNullOrEmpty(hint) ? null : hint,
            tags);
    }

    private static string GetString(TableEntity entity, string propertyName) =>
        entity.TryGetValue(propertyName, out var value) && value is string text
            ? text
            : throw new InvalidOperationException(
                $"Table entity '{entity.PartitionKey}/{entity.RowKey}' is missing string property '{propertyName}'.");

    private static string GetCardsPartitionKey(string collectionId) => $"collection:{collectionId}";
}
