using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;

/// <summary>A tool in the collection or on its wishlist.</summary>
public record GetMyToolsQueryReply
{
    public required Guid Key { get; init; }

    /// <summary>What it is, e.g. "Angled blush brush".</summary>
    public required string Name { get; init; }

    public required ToolType Type { get; init; }

    /// <summary>Who made it. Empty when unknown.</summary>
    public string? Brand { get; init; }

    /// <summary>Model name or number, e.g. "F40". Empty when unknown.</summary>
    public string? Model { get; init; }

    /// <summary>Colour or special edition, e.g. "Rose gold". Empty when unknown.</summary>
    public string? Colour { get; init; }

    /// <summary>How many of this exact tool there are. At least one.</summary>
    public required int Quantity { get; init; }

    /// <summary>How worn it is.</summary>
    public required ItemCondition Condition { get; init; }

    public required CollectionStatus Status { get; init; }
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

    /// <summary>The owner's own pictures, in the order they were added.</summary>
    public IReadOnlyList<Guid> PictureKeys { get; init; } = [];

    /// <summary>The own picture chosen as thumbnail. Empty when that is <see cref="ThumbnailUrl"/>.</summary>
    public Guid? ThumbnailPictureKey { get; init; }
}
