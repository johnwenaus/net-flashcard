using System.ComponentModel.DataAnnotations;

namespace FlashcardApi.Models;

public sealed class CollectionRequest
{
    [Required]
    [StringLength(100)]
    [NotWhiteSpace]
    public string? Name { get; init; }
}
