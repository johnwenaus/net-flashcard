using System.ComponentModel.DataAnnotations;

namespace FlashcardApi.Models;

public sealed class CardRequest : IValidatableObject
{
    [Required]
    [StringLength(5_000)]
    [NotWhiteSpace]
    public string? Front { get; init; }

    [Required]
    [StringLength(5_000)]
    [NotWhiteSpace]
    public string? Back { get; init; }

    [StringLength(1_000)]
    public string? Hint { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags is { Count: > 20 })
        {
            yield return new ValidationResult("A card can have at most 20 tags.", [nameof(Tags)]);
            yield break;
        }

        if (Tags is null)
        {
            yield break;
        }

        for (var index = 0; index < Tags.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(Tags[index]) || Tags[index].Length > 50)
            {
                yield return new ValidationResult(
                    "Tags must contain between 1 and 50 non-whitespace characters.",
                    [nameof(Tags)]);
                yield break;
            }
        }
    }
}
