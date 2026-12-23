using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;

/// <summary>A product as Makeup API knows it.</summary>
public record SearchMakeupApiProductsQueryReply
{
    public required string Name { get; init; }

    /// <summary>Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Empty when it is a kind of product this app doesn't know.</summary>
    public ProductCategory? Category { get; init; }

    /// <summary>What it is within its category, e.g. "Lip gloss". Empty when unknown.</summary>
    public string? Type { get; init; }

    /// <summary>What it says about itself, e.g. "Vegan".</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>The picture for in the collection. Empty when there is none.</summary>
    public string? ThumbnailUrl { get; init; }
}
