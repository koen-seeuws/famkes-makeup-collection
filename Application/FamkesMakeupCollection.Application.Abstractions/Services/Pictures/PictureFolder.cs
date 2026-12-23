using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>Where all pictures of one item in a collection are stored.</summary>
/// <param name="CollectionId">The collection's key: its owner's account id.</param>
public sealed record PictureFolder(string CollectionId, CollectionItemType ItemType, Guid ItemKey)
{
    /// <summary>
    /// The path in the storage, with forward slashes and none at the end: {collection id}/{products|tools}/{item key}.
    /// </summary>
    public string Path => $"{CollectionFolder}/{ItemTypeFolder}/{ItemKey:D}";

    /// <summary>
    /// Lowercase, because collection ids are matched ignoring case, and escaped (dots too), so an id can never point
    /// outside its own folder.
    /// </summary>
    private string CollectionFolder => string.IsNullOrWhiteSpace(CollectionId)
        ? throw new InvalidOperationException("A picture needs a collection to be stored in.")
        : Uri.EscapeDataString(CollectionId.ToLowerInvariant()).Replace(".", "%2E");

    private string ItemTypeFolder => ItemType switch
    {
        CollectionItemType.Product => "products",
        CollectionItemType.Tool => "tools",
        _ => throw new InvalidOperationException($"Pictures of a '{ItemType}' have no folder.")
    };
}
