namespace ShopLite.Api.Common;

/// <summary>
/// Builds safe SQL <c>LIKE</c> / <c>ILIKE</c> patterns from user input.
/// </summary>
/// <remarks>
/// In LIKE, <c>%</c> means "any text" and <c>_</c> means "any one character". If a shopper searches
/// for <c>100%</c> we must treat that % as a real percent sign, not a wildcard, so we escape it.
/// Pass <see cref="EscapeCharacter"/> to <c>EF.Functions.Like/ILike</c> so PostgreSQL knows the escape.
/// </remarks>
public static class LikePattern
{
    /// <summary>The escape character used in the generated patterns.</summary>
    public const string EscapeCharacter = "\\";

    /// <summary>
    /// Returns a "contains" pattern: <c>%term%</c> with any <c>\</c>, <c>%</c> or <c>_</c> in the term escaped.
    /// </summary>
    /// <param name="term">Raw text typed by the user.</param>
    public static string Contains(string term)
    {
        ArgumentNullException.ThrowIfNull(term);

        var escaped = term
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)   // escape the escape char first
            .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
            .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal);

        return "%" + escaped + "%";
    }
}
