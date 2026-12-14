namespace FlashcardApi.Models;

public sealed record FlashcardCard(
    string Id,
    string CollectionId,
    string Front,
    string Back,
    string? Hint,
    IReadOnlyList<string> Tags);
