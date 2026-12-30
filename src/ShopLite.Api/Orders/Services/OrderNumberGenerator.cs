using System.Security.Cryptography;

namespace ShopLite.Api.Orders.Services;

/// <summary>
/// Generates order numbers like <c>SL-20261224-7F3A9C</c>: prefix, UTC date, 6 random hex characters.
/// </summary>
/// <remarks>
/// Readable over the phone, sortable by day, and not guessable (unlike 1, 2, 3...).
/// 16.7 million combinations per day; the unique index on order_number catches the extremely rare collision.
/// </remarks>
public sealed class OrderNumberGenerator(TimeProvider timeProvider) : IOrderNumberGenerator
{
    /// <inheritdoc />
    public string Generate()
    {
        var date = timeProvider.GetUtcNow().ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        var random = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));   // 3 bytes → 6 hex characters
        return $"SL-{date}-{random}";
    }
}
