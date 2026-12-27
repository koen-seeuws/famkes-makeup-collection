namespace FamkesMakeupCollection.Presentation.Contracts.Tools;

/// <summary>A tool to add to the collection or the wishlist.</summary>
public record AddToolRequest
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

    /// <summary>
    /// Which of the pictures sent along as files represents the item, counted from 0. Empty when that is the one at
    /// <see cref="ThumbnailUrl"/>.
    /// </summary>
    public int? ThumbnailPictureIndex { get; init; }
}
