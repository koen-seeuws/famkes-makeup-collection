using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>The columns products and tools have in common: they belong to a collection, owned or wished for.</summary>
public abstract class CollectionItem
{
    public int Id { get; set; }

    /// <summary>The domain key of the item (unique).</summary>
    public required Guid Key { get; set; }

    public int Quantity { get; set; } = 1;
    public CollectionStatus Status { get; set; }
    public DateOnly? PurchaseDate { get; set; }
    public decimal? RetailPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public PurchaseOrigin? PurchaseOrigin { get; set; }
    public string? Notes { get; set; }
    public string? ThumbnailUrl { get; set; }

    /// <summary>In UTC. Empty for what was added before this column was there; the ids tell in which order that was.</summary>
    public DateTime? AddedAt { get; set; }

    public int MakeupCollectionId { get; set; }
    public MakeupCollection MakeupCollection { get; set; } = null!;
}
