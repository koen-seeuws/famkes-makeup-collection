using System.Collections.Immutable;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>The owner's own pictures of an item, in the order they were added, and which one is its thumbnail.</summary>
public record ItemPictures
{
    public static readonly ItemPictures None = new();

    public ImmutableList<ItemPicture> All { get; init; } = [];

    /// <summary>The picture chosen as the item's thumbnail. Empty when none is: the item's thumbnail URL is used then.</summary>
    public Guid? ThumbnailKey { get; init; }

    public bool Contains(Guid key) => All.Any(p => p.Key == key);

    internal ItemPictures Add(ItemPicture picture)
    {
        if (All.Count >= CollectionItemLimits.MaxPictures)
            throw new InvalidOperationException($"An item cannot have more than {CollectionItemLimits.MaxPictures} pictures.");

        return this with { All = All.Add(picture) };
    }

    /// <summary>Removes pictures; when the thumbnail is one of them, the item goes back to its thumbnail URL.</summary>
    internal ItemPictures Remove(IReadOnlyCollection<Guid> keys) => this with
    {
        All = All.RemoveAll(p => keys.Contains(p.Key)),
        ThumbnailKey = ThumbnailKey is { } key && keys.Contains(key) ? null : ThumbnailKey
    };

    internal ItemPictures SelectThumbnail(Guid? key)
    {
        if (key is { } picture && !Contains(picture))
            throw new InvalidOperationException("The picture chosen as thumbnail was deleted in the meantime. Choose another one.");

        return this with { ThumbnailKey = key };
    }
}
