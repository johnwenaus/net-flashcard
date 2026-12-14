using Azure.Data.Tables;
using FlashcardApi.Models;
using FlashcardApi.Services;
using Microsoft.Extensions.Configuration;

namespace FlashcardApi.Tests;

public sealed class TableFlashcardRepositoryTests : IAsyncLifetime
{
    private readonly TableClient _table;
    private readonly IFlashcardRepository _repository;

    public TableFlashcardRepositoryTests()
    {
        var connectionString = Environment.GetEnvironmentVariable("FLASHCARD_TABLE_STORAGE_CONNECTION_STRING")
            ?? "UseDevelopmentStorage=true";
        var tableName = $"flashcardtests{Guid.NewGuid():N}";
        _table = new TableClient(connectionString, tableName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TableStorageConnectionString"] = connectionString,
                ["TableStorageTableName"] = tableName
            })
            .Build();
        _repository = new TableFlashcardRepository(configuration);
    }

    public async Task InitializeAsync() =>
        await _table.CreateIfNotExistsAsync();

    public async Task DisposeAsync() =>
        await _table.DeleteAsync();

    [Fact]
    public async Task Collection_crud_generates_unique_ids_and_returns_missing_records()
    {
        var first = await _repository.CreateCollectionAsync("Biology", CancellationToken.None);
        var second = await _repository.CreateCollectionAsync("Chemistry", CancellationToken.None);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(first, await _repository.GetCollectionAsync(first.Id, CancellationToken.None));

        var updated = await _repository.UpdateCollectionAsync(
            first.Id,
            "Life sciences",
            CancellationToken.None);
        Assert.Equal("Life sciences", updated?.Name);

        var collections = await _repository.GetCollectionsAsync(CancellationToken.None);
        Assert.Equal(["Chemistry", "Life sciences"], collections.Select(item => item.Name));

        Assert.False(await _repository.DeleteCollectionAsync("missing", CancellationToken.None));
        Assert.Null(await _repository.UpdateCollectionAsync("missing", "Unknown", CancellationToken.None));
        Assert.True(await _repository.DeleteCollectionAsync(first.Id, CancellationToken.None));
        Assert.Null(await _repository.GetCollectionAsync(first.Id, CancellationToken.None));
        Assert.False(await _repository.DeleteCollectionAsync(first.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Card_crud_is_scoped_to_its_collection()
    {
        var collection = await _repository.CreateCollectionAsync("Biology", CancellationToken.None);
        var otherCollection = await _repository.CreateCollectionAsync("Chemistry", CancellationToken.None);
        var request = new CardRequest
        {
            Front = " Mitochondria ",
            Back = " The powerhouse of the cell ",
            Hint = " Recall the phrase ",
            Tags = [" cell ", "biology"]
        };

        var card = await _repository.CreateCardAsync(collection.Id, request, CancellationToken.None);
        var anotherCard = await _repository.CreateCardAsync(
            collection.Id,
            new CardRequest { Front = "Nucleus", Back = "Contains DNA" },
            CancellationToken.None);

        Assert.NotNull(card);
        Assert.NotNull(anotherCard);
        Assert.NotEqual(card.Id, anotherCard.Id);
        Assert.Equal("Mitochondria", card.Front);
        Assert.Equal("The powerhouse of the cell", card.Back);
        Assert.Equal("Recall the phrase", card.Hint);
        Assert.Equal(["cell", "biology"], card.Tags);

        var cards = await _repository.GetCardsAsync(collection.Id, CancellationToken.None);
        Assert.NotNull(cards);
        Assert.Equal(2, cards.Count);
        Assert.Empty(await _repository.GetCardsAsync(otherCollection.Id, CancellationToken.None) ?? []);
        Assert.Null(await _repository.GetCardAsync(otherCollection.Id, card.Id, CancellationToken.None));

        var updated = await _repository.UpdateCardAsync(
            collection.Id,
            card.Id,
            new CardRequest { Front = "Updated question", Back = "Updated answer", Tags = ["updated"] },
            CancellationToken.None);
        Assert.Equal("Updated question", updated?.Front);
        Assert.Null(updated?.Hint);
        Assert.Equal(["updated"], updated?.Tags);

        Assert.Null(await _repository.UpdateCardAsync(
            otherCollection.Id,
            card.Id,
            request,
            CancellationToken.None));
        Assert.False(await _repository.DeleteCardAsync(otherCollection.Id, card.Id, CancellationToken.None));
        Assert.True(await _repository.DeleteCardAsync(collection.Id, card.Id, CancellationToken.None));
        Assert.Null(await _repository.GetCardAsync(collection.Id, card.Id, CancellationToken.None));
        Assert.False(await _repository.DeleteCardAsync(collection.Id, card.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Deleting_collection_cascades_to_cards_and_rejects_orphan_cards()
    {
        var collection = await _repository.CreateCollectionAsync("Biology", CancellationToken.None);
        var card = await _repository.CreateCardAsync(
            collection.Id,
            new CardRequest { Front = "Question", Back = "Answer" },
            CancellationToken.None);
        Assert.NotNull(card);

        Assert.True(await _repository.DeleteCollectionAsync(collection.Id, CancellationToken.None));
        Assert.Null(await _repository.GetCardsAsync(collection.Id, CancellationToken.None));
        Assert.Null(await _repository.GetCardAsync(collection.Id, card.Id, CancellationToken.None));
        Assert.False(await _repository.DeleteCardAsync(collection.Id, card.Id, CancellationToken.None));
        Assert.Null(await _repository.CreateCardAsync(
            collection.Id,
            new CardRequest { Front = "Orphan", Back = "Card" },
            CancellationToken.None));
    }
}
