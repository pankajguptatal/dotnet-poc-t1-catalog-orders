namespace ShopLite.Api.Catalog.Contracts;

/// <summary>
/// A small reference to a category, embedded inside other responses (e.g. a product's category).
/// </summary>
/// <param name="Id">Category id.</param>
/// <param name="Name">Category name, e.g. "Electronics".</param>
public sealed record CategoryRefDto(Guid Id, string Name);
