namespace FamkesMakeupCollection.Presentation.Contracts.Pictures;

/// <summary>
/// What changes about someone's own pictures of an existing item, saved together with the item. New pictures are sent along as
/// files (see <see cref="ItemUpload"/>).
/// </summary>
public record PictureChangesRequest
{
    /// <summary>The keys of the pictures to delete. Ones that are already gone are skipped.</summary>
    public IReadOnlyList<Guid> Deleted { get; init; } = [];

    /// <summary>Which picture represents the item from now on. Empty to leave that as it is.</summary>
    public ThumbnailRequest? Thumbnail { get; init; }

    /// <summary>One of the item's own pictures, or one of the new ones. With neither, that is the one at its thumbnail URL.</summary>
    public record ThumbnailRequest
    {
        public Guid? PictureKey { get; init; }

        /// <summary>The position of a new picture in the request, counted from 0.</summary>
        public int? AddedIndex { get; init; }
    }
}
