namespace FitEdu.Application.Common;

/// <summary>
/// Turns a search box text into a "contains" pattern for <c>EF.Functions.Like(column, pattern, LikeSearch.EscapeCharacter)</c>.
/// The text is trimmed and cut to <see cref="MaxLength"/> characters, and the LIKE wildcards in it (%, _ and [)
/// are escaped, so "100%" finds the text "100%" and not everything that starts with "100".
/// </summary>
public static class LikeSearch
{
    /// <summary>The ESCAPE character to hand to <c>EF.Functions.Like</c>.</summary>
    public const string EscapeCharacter = "\\";

    /// <summary>The longest search text that is used; the rest is dropped.</summary>
    public const int MaxLength = 100;

    /// <summary>The "contains" pattern for <paramref name="search"/>, or null when it is blank (no filter).</summary>
    public static string? ContainsPattern(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return null;

        var text = search.Trim();
        if (text.Length > MaxLength)
            text = text[..MaxLength];

        var escaped = text
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)
            .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
            .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal)
            .Replace("[", EscapeCharacter + "[", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
