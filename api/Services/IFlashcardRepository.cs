using FlashcardApi.Models;

namespace FlashcardApi.Services;

public interface IFlashcardRepository
{
    Task<IReadOnlyList<FlashcardCollection>> GetCollectionsAsync(CancellationToken cancellationToken);

    Task<FlashcardCollection?> GetCollectionAsync(string collectionId, CancellationToken cancellationToken);

    Task<FlashcardCollection> CreateCollectionAsync(string name, CancellationToken cancellationToken);

    Task<FlashcardCollection?> UpdateCollectionAsync(
        string collectionId,
        string name,
        CancellationToken cancellationToken);

    Task<bool> DeleteCollectionAsync(string collectionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FlashcardCard>?> GetCardsAsync(
        string collectionId,
        CancellationToken cancellationToken);

    Task<FlashcardCard?> GetCardAsync(
        string collectionId,
        string cardId,
        CancellationToken cancellationToken);

    Task<FlashcardCard?> CreateCardAsync(
        string collectionId,
        CardRequest request,
        CancellationToken cancellationToken);

    Task<FlashcardCard?> UpdateCardAsync(
        string collectionId,
        string cardId,
        CardRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteCardAsync(
        string collectionId,
        string cardId,
        CancellationToken cancellationToken);
}
