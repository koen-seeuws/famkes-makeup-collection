using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Commands;

/// <summary>What changes about the owner's own pictures of an existing item, saved together with the item itself.</summary>
public record PictureChanges
{
    public static readonly PictureChanges None = new();

    /// <summary>
    /// The new pictures, in the order they are added: JPEG, PNG or WebP images of at most
    /// <see cref="CollectionItemLimits.MaxPictureBytes"/> each.
    /// </summary>
    public IReadOnlyList<byte[]> Added { get; init; } = [];

    /// <summary>The keys of the pictures to delete. Ones that are already gone are skipped.</summary>
    public IReadOnlyList<Guid> Deleted { get; init; } = [];

    /// <summary>Which picture represents the item from now on. Empty to leave that as it is.</summary>
    public ThumbnailChoice? Thumbnail { get; init; }
}

/// <summary>
/// The picture that represents an item: one it already has, or one that is added at the same time. With neither, that is
/// the one at its thumbnail URL.
/// </summary>
public record ThumbnailChoice
{
    public Guid? PictureKey { get; init; }

    /// <summary>The position in <see cref="PictureChanges.Added"/>, counted from 0.</summary>
    public int? AddedIndex { get; init; }
}
