namespace ShopLite.Api.Common;

/// <summary>Weeks 1–2: no login. Everyone is the same demo shopper and admin screens are open (PRD §2).</summary>
public sealed class DemoCurrentUser : ICurrentUser
{
    public const string DemoShopperId = "demo-shopper";

    public string Id => DemoShopperId;

    public bool IsAdmin => true;
}
