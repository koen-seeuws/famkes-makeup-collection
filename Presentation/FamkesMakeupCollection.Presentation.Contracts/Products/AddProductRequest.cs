namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>A product to add to the collection or the wishlist.</summary>
public record AddProductRequest
{
    public required string Name { get; init; }
    public required string Brand { get; init; }
    public required ProductCategory Category { get; init; }
    public string? Type { get; init; }
    public string? Line { get; init; }

    /// <summary>The colour family of the collection that it belongs to.</summary>
    public Guid? ColourFamilyKey { get; init; }

    public string? Shade { get; init; }

    /// <summary>The finish of the collection that it has.</summary>
    public Guid? FinishKey { get; init; }

    public string? Edition { get; init; }
    public string? Size { get; init; }

    /// <summary>The labels of the collection that it is marked with.</summary>
    public IReadOnlyList<Guid> LabelKeys { get; init; } = [];

    public string? Barcode { get; init; }
    public int Quantity { get; init; } = 1;
    public CollectionStatus Status { get; init; }
    public UsageStatus? UsageStatus { get; init; }
    public DateOnly? OpenedOn { get; init; }
    public int? PeriodAfterOpeningMonths { get; init; }
    public DateOnly? ExpiresOn { get; init; }
    public DateOnly? PurchaseDate { get; init; }
    public decimal? RetailPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
    public PurchaseOrigin? PurchaseOrigin { get; init; }
    public string? Notes { get; init; }
    public string? ThumbnailUrl { get; init; }

    /// <summary>
    /// Which of the pictures sent along as files represents the item, counted from 0. Empty when that is the one at
    /// <see cref="ThumbnailUrl"/>.
    /// </summary>
    public int? ThumbnailPictureIndex { get; init; }
}
