using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>
/// Something to put on: makeup, and what goes with it, such as skincare and perfume. What it is used with is a
/// <see cref="Tool"/>.
/// </summary>
public partial record Product : CollectionItem
{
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

    /// <summary>The colour family of its collection that it belongs to. Empty when unknown.</summary>
    public Guid? ColourFamilyKey { get; init; }

    /// <summary>The colour, by name or number, e.g. "04 Rosewood". Empty when it has none.</summary>
    public string? Shade { get; init; }

    /// <summary>The finish of its collection that tells how it looks once it is on. Empty when unknown.</summary>
    public Guid? FinishKey { get; init; }

    /// <summary>The limited edition or collaboration, e.g. "Holiday 2026". Empty for the regular range.</summary>
    public string? Edition { get; init; }

    /// <summary>How much is in it, as printed on it, e.g. "3.5 g" or "30 ml". Empty when unknown.</summary>
    public string? Size { get; init; }

    /// <summary>The labels of its collection that it is marked with, in no particular order.</summary>
    public IReadOnlyList<Guid> LabelKeys { get; init; } = [];

    /// <summary>The digits of its EAN or UPC barcode. Empty when unknown.</summary>
    public string? Barcode { get; init; }

    /// <summary>How many of this exact product there are, backups included. At least one.</summary>
    public int Quantity { get; init; } = 1;

    public CollectionStatus Status { get; init; } = CollectionStatus.Owned;

    /// <summary>How far it is through its life. Empty when not tracked, and for wishlist items.</summary>
    public UsageStatus? UsageStatus { get; init; }

    /// <summary>When it was opened. Only kept for a product that has been opened; empty when unknown.</summary>
    public DateOnly? OpenedOn { get; init; }

    /// <summary>How many months it keeps once opened: the number in the open jar symbol. Empty when unknown.</summary>
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>The expiry date printed on it. Empty when there is none, and for wishlist items.</summary>
    public DateOnly? ExpiresOn { get; init; }

    public DateOnly? PurchaseDate { get; init; }

    /// <summary>What all of them together normally cost in the shop, whatever was paid. Empty when unknown.</summary>
    public decimal? RetailPrice { get; init; }

    /// <summary>What was paid for all of them together.</summary>
    public decimal? PurchasePrice { get; init; }

    /// <summary>Bought new, got as a gift or secondhand. Empty when unknown, and for wishlist items.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; init; }

    public string? Notes { get; init; }

    /// <summary>Absolute http(s) URL of a picture. Kept when an own picture is the thumbnail.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>
    /// The day it is best used by: the expiry date printed on it, or the end of the period after opening when that comes
    /// first. Empty when neither is known.
    /// </summary>
    public DateOnly? UseBy => ProductShelfLife.UseBy(OpenedOn, PeriodAfterOpeningMonths, ExpiresOn);
}
