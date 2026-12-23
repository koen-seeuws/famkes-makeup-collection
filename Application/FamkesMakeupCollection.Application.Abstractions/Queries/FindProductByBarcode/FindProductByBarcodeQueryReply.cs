using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;

/// <summary>A product as the catalog (INCI API) knows it. Its ingredients are left out: they are not tracked.</summary>
public record FindProductByBarcodeQueryReply
{
    /// <summary>The digits of the barcode, without spaces or dashes.</summary>
    public required string Barcode { get; init; }

    public required string Name { get; init; }

    /// <summary>Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Empty when the catalog's own category does not tell.</summary>
    public ProductCategory? Category { get; init; }

    /// <summary>What it is within its category, e.g. "Lipstick". Empty when unknown.</summary>
    public string? Type { get; init; }

    /// <summary>What it says about itself, e.g. "Vegan" or "SPF 30".</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>How many months it keeps once opened. Empty when unknown.</summary>
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>The picture for in the collection. Empty when there is none, or when the subscription doesn't include pictures.</summary>
    public string? ThumbnailUrl { get; init; }
}
