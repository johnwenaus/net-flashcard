namespace FlashcardApi.Functions;

internal static class RouteId
{
    public static bool TryNormalize(string value, out string normalized)
    {
        if (Guid.TryParse(value, out var id))
        {
            normalized = id.ToString("N");
            return true;
        }

        normalized = string.Empty;
        return false;
    }
}
