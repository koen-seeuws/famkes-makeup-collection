namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>A product in the collection or on the wishlist.</summary>
public record GetMyProductsResponse
{
    public required Guid Key { get; init; }
    public required string Name { get; init; }
    public required string Brand { get; init; }
    public required ProductCategory Category { get; init; }
    public string? Type { get; init; }
    public string? Line { get; init; }
    public ColourFamilyResponse? ColourFamily { get; init; }
    public string? Shade { get; init; }
    public FinishResponse? Finish { get; init; }
    public string? Edition { get; init; }
    public string? Size { get; init; }
    public IReadOnlyList<LabelResponse> Labels { get; init; } = [];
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

    /// <summary>When it was added, in UTC. Empty when that is not known.</summary>
    public DateTime? AddedAt { get; init; }

    public string? Notes { get; init; }
    public string? ThumbnailUrl { get; init; }

    /// <summary>The day it is best used by. Empty when unknown.</summary>
    public DateOnly? UseBy { get; init; }

    /// <summary>The owner's own pictures, in the order they were added.</summary>
    public IReadOnlyList<Guid> PictureKeys { get; init; } = [];

    /// <summary>The own picture chosen as thumbnail. Empty when that is <see cref="ThumbnailUrl"/>.</summary>
    public Guid? ThumbnailPictureKey { get; init; }

    /// <summary>A finish of the collection.</summary>
    public record FinishResponse
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }

    /// <summary>A colour family of the collection.</summary>
    public record ColourFamilyResponse
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }

    /// <summary>A label of the collection.</summary>
    public record LabelResponse
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }
}
