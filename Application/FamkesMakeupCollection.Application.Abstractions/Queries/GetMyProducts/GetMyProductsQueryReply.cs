using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;

/// <summary>A product in the collection or on its wishlist.</summary>
public record GetMyProductsQueryReply
{
    public required Guid Key { get; init; }

    /// <summary>What it is called, e.g. "Matte Velvet Lipstick".</summary>
    public required string Name { get; init; }

    /// <summary>Who makes it. Products are grouped by it.</summary>
    public required string Brand { get; init; }

    /// <summary>What part of a routine it is for.</summary>
    public required ProductCategory Category { get; init; }

    /// <summary>What it is within its category, e.g. "Lipstick" or "Mascara". Empty when unknown.</summary>
    public string? Type { get; init; }

    /// <summary>The range of the brand it belongs to. Empty when unknown.</summary>
    public string? Line { get; init; }
    public ColourFamilyReply? ColourFamily { get; init; }

    /// <summary>The colour, by name or number, e.g. "04 Rosewood". Empty when it has none.</summary>
    public string? Shade { get; init; }

    /// <summary>How it looks once it is on. Empty when unknown.</summary>
    public FinishReply? Finish { get; init; }

    /// <summary>The limited edition or collaboration, e.g. "Holiday 2026". Empty for the regular range.</summary>
    public string? Edition { get; init; }

    /// <summary>How much is in it, as printed on it, e.g. "3.5 g" or "30 ml". Empty when unknown.</summary>
    public string? Size { get; init; }

    /// <summary>What the owner marked it with, by name.</summary>
    public IReadOnlyList<LabelReply> Labels { get; init; } = [];

    /// <summary>The digits of its EAN or UPC barcode. Empty when unknown.</summary>
    public string? Barcode { get; init; }

    /// <summary>How many of this exact product there are, backups included. At least one.</summary>
    public required int Quantity { get; init; }

    public required CollectionStatus Status { get; init; }

    /// <summary>How far it is through its life. Empty when not tracked, and for wishlist items.</summary>
    public UsageStatus? UsageStatus { get; init; }

    /// <summary>When it was opened. Only kept for a product that has been opened; empty when unknown.</summary>
    public DateOnly? OpenedOn { get; init; }

    /// <summary>How many months it keeps once opened: the number in the open jar symbol. Empty when unknown.</summary>
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>The expiry date printed on it. Empty when there is none, and for wishlist items.</summary>
    public DateOnly? ExpiresOn { get; init; }

    public DateOnly? PurchaseDate { get; init; }

    /// <summary>What all of them together normally cost in the shop, whatever was paid. Empty when unknown, or when the user may not see prices.</summary>
    public decimal? RetailPrice { get; init; }

    /// <summary>What was paid for all of them together. Empty when unknown, or when the user may not see prices.</summary>
    public decimal? PurchasePrice { get; init; }

    /// <summary>Bought new, got as a gift or secondhand. Empty when unknown, and for wishlist items.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; init; }

    /// <summary>When it was added, in UTC. Empty when that is not known.</summary>
    public DateTime? AddedAt { get; init; }

    /// <summary>Empty when there are none, or when the user may not see them.</summary>
    public string? Notes { get; init; }

    /// <summary>Absolute http(s) URL of a picture.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>The day it is best used by. Empty when unknown.</summary>
    public DateOnly? UseBy { get; init; }

    /// <summary>The owner's own pictures, in the order they were added.</summary>
    public IReadOnlyList<Guid> PictureKeys { get; init; } = [];

    /// <summary>The own picture chosen as thumbnail. Empty when that is <see cref="ThumbnailUrl"/>.</summary>
    public Guid? ThumbnailPictureKey { get; init; }

    /// <summary>A finish of the collection.</summary>
    public record FinishReply
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }

    /// <summary>A colour family of the collection.</summary>
    public record ColourFamilyReply
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }

    /// <summary>A label of the collection.</summary>
    public record LabelReply
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
    }
}
