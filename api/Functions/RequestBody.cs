using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FlashcardApi.Functions;

internal static class RequestBody
{
    public static async Task<(T? Value, IActionResult? Error)> ReadAndValidateAsync<T>(HttpRequest request)
        where T : class
    {
        T? value;
        try
        {
            value = await request.ReadFromJsonAsync<T>();
        }
        catch (JsonException)
        {
            return (null, new BadRequestObjectResult(new { error = "Request body must contain valid JSON." }));
        }

        if (value is null)
        {
            return (null, new BadRequestObjectResult(new { error = "Request body is required." }));
        }

        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true))
        {
            return (value, null);
        }

        var errors = results
            .SelectMany(result =>
                (result.MemberNames.Any() ? result.MemberNames : [string.Empty])
                .Select(memberName => new
                {
                    MemberName = memberName,
                    Message = result.ErrorMessage ?? "The value is invalid."
                }))
            .GroupBy(error => error.MemberName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Message).ToArray());

        return (null, new BadRequestObjectResult(new { errors }));
    }
}
