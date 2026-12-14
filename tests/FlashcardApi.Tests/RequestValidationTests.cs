using System.ComponentModel.DataAnnotations;
using FlashcardApi.Models;

namespace FlashcardApi.Tests;

public sealed class RequestValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Collection_name_is_required_and_cannot_be_whitespace(string? name)
    {
        var request = new CollectionRequest { Name = name };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void Collection_name_cannot_exceed_100_characters()
    {
        var request = new CollectionRequest { Name = new string('a', 101) };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void Collection_name_within_limits_is_valid()
    {
        var request = new CollectionRequest { Name = "Biology" };

        Assert.True(IsValid(request));
    }

    [Fact]
    public void Card_front_and_back_are_required_and_cannot_be_whitespace()
    {
        var missingFront = new CardRequest { Back = "Answer" };
        var whitespaceBack = new CardRequest { Front = "Question", Back = "  " };

        Assert.False(IsValid(missingFront));
        Assert.False(IsValid(whitespaceBack));
    }

    [Fact]
    public void Card_tags_are_limited_to_20_non_whitespace_values_of_at_most_50_characters()
    {
        var tooManyTags = new CardRequest
        {
            Front = "Question",
            Back = "Answer",
            Tags = Enumerable.Repeat("tag", 21).ToArray()
        };
        var whitespaceTag = new CardRequest
        {
            Front = "Question",
            Back = "Answer",
            Tags = ["  "]
        };
        var longTag = new CardRequest
        {
            Front = "Question",
            Back = "Answer",
            Tags = [new string('a', 51)]
        };

        Assert.False(IsValid(tooManyTags));
        Assert.False(IsValid(whitespaceTag));
        Assert.False(IsValid(longTag));
    }

    [Fact]
    public void Card_without_optional_hint_or_tags_is_valid()
    {
        var request = new CardRequest { Front = "Question", Back = "Answer" };

        Assert.True(IsValid(request));
    }

    private static bool IsValid(object value) =>
        Validator.TryValidateObject(value, new ValidationContext(value), [], validateAllProperties: true);
}
