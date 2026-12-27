using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;

public record UpdateToolCommand : ICommand
{
    public required Guid Key { get; init; }

    /// <summary>What it is, e.g. "Angled blush brush".</summary>
    public required string Name { get; init; }

    public ToolType Type { get; init; }

    /// <summary>Who made it. Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Model name or number, e.g. "F40". Empty when unknown.</summary>
    public string? Model { get; init; }

    /// <summary>Colour or special edition, e.g. "Rose gold". Empty when unknown.</summary>
    public string? Colour { get; init; }

    /// <summary>How many of this exact tool there are. At least one.</summary>
    public int Quantity { get; init; } = 1;

    /// <summary>How worn it is.</summary>
    public ItemCondition Condition { get; init; }

    public CollectionStatus Status { get; init; }
    public DateOnly? PurchaseDate { get; init; }

    /// <summary>What all of them together normally cost in the shop, whatever was paid.</summary>
    public decimal? RetailPrice { get; init; }

    /// <summary>What was paid for all of them together.</summary>
    public decimal? PurchasePrice { get; init; }

    /// <summary>Bought new, got as a gift or secondhand. Empty when unknown, and for wishlist items.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; init; }

    public string? Notes { get; init; }

    /// <summary>Absolute http(s) URL of a picture shown on the item's card.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>What changes about the owner's own pictures of the item.</summary>
    public PictureChanges Pictures { get; init; } = PictureChanges.None;
}
