using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>
/// A brush, sponge, mirror, organiser... anything that goes with makeup but is not put on itself. The product catalog
/// (INCI API) does not know tools, so they are always entered by hand.
/// </summary>
public partial record Tool : CollectionItem
{
    /// <summary>What it is, e.g. "Angled blush brush".</summary>
    public required string Name { get; init; }

    public ToolType Type { get; init; } = ToolType.Brush;

    /// <summary>Who made it. Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Model name or number, e.g. "F40". Empty when unknown.</summary>
    public string? Model { get; init; }

    /// <summary>Colour or special edition, e.g. "Rose gold". Empty when unknown.</summary>
    public string? Colour { get; init; }

    /// <summary>How many of this exact tool there are. At least one.</summary>
    public int Quantity { get; init; } = 1;

    /// <summary>How worn it is.</summary>
    public ItemCondition Condition { get; init; } = ItemCondition.Good;

    public CollectionStatus Status { get; init; } = CollectionStatus.Owned;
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
}
