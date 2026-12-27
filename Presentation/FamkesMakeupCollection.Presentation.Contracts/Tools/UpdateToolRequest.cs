using FamkesMakeupCollection.Presentation.Contracts.Pictures;

namespace FamkesMakeupCollection.Presentation.Contracts.Tools;

/// <summary>The new details of a tool in the collection or on the wishlist.</summary>
public record UpdateToolRequest
{
    public required string Name { get; init; }
    public ToolType Type { get; init; }
    public string? Brand { get; init; }
    public string? Model { get; init; }
    public string? Colour { get; init; }
    public int Quantity { get; init; } = 1;
    public ItemCondition Condition { get; init; }
    public CollectionStatus Status { get; init; }
    public DateOnly? PurchaseDate { get; init; }
    public decimal? RetailPrice { get; init; }
    public decimal? PurchasePrice { get; init; }
    public PurchaseOrigin? PurchaseOrigin { get; init; }
    public string? Notes { get; init; }
    public string? ThumbnailUrl { get; init; }

    /// <summary>What changes about the owner's own pictures of the item. Empty when nothing does.</summary>
    public PictureChangesRequest? Pictures { get; init; }
}
