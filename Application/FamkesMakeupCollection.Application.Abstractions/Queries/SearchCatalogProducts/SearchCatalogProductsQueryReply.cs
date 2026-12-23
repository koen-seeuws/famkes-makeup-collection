using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;

/// <summary>A product as the catalog (Open Beauty Facts) knows it. Volunteers fill that in, so a lot can be missing.</summary>
public record SearchCatalogProductsQueryReply
{
    /// <summary>The digits of the barcode, without spaces or dashes. Empty when the catalog has another kind of code for it.</summary>
    public string? Barcode { get; init; }

    public required string Name { get; init; }

    /// <summary>Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Empty when the catalog's own categories don't tell.</summary>
    public ProductCategory? Category { get; init; }

    /// <summary>What it is within its category, e.g. "Lipsticks". Empty when unknown.</summary>
    public string? Type { get; init; }

    /// <summary>How much is in it, e.g. "3.5 g". Empty when unknown.</summary>
    public string? Size { get; init; }

    /// <summary>What it says about itself, e.g. "Vegan".</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>How many months it keeps once opened. Empty when unknown.</summary>
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>A small picture, to recognise it in a list. Empty when there is none.</summary>
    public string? PreviewUrl { get; init; }

    /// <summary>The picture for in the collection. Empty when there is none.</summary>
    public string? ThumbnailUrl { get; init; }
}
