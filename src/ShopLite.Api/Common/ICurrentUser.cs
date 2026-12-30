namespace ShopLite.Api.Common;

/// <summary>Who is calling. Services depend on this, so switching from the demo user to JWT is one DI line.</summary>
public interface ICurrentUser
{
    string Id { get; }

    bool IsAdmin { get; }
}
