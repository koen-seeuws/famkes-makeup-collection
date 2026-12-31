using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// The pictures of a product or tool: the one at its thumbnail URL and the owner's own, and which of them represents the
/// item. Changes stay in here until they are saved, together with the item.
/// </summary>
public sealed class ItemPicturesModel
{
    private readonly Dictionary<Guid, NewPicture> _newPictures = [];
    private readonly IReadOnlyList<Guid> _savedKeys;
    private readonly Guid? _savedThumbnailKey;

    private ItemPicturesModel(CollectionItemType itemType, Guid? itemKey, string? webUrl, IReadOnlyList<Guid> keys, Guid? thumbnailKey)
    {
        ItemType = itemType;
        ItemKey = itemKey;
        WebUrl = webUrl;
        Keys = _savedKeys = keys;
        ThumbnailKey = _savedThumbnailKey = thumbnailKey;
    }

    public CollectionItemType ItemType { get; }

    /// <summary>The item's key. Empty for a new item, until it is added.</summary>
    public Guid? ItemKey { get; set; }

    public bool IsNew => ItemKey is null;

    /// <summary>The item's thumbnail URL. Stays the same when one of the owner's own pictures is chosen instead.</summary>
    public string? WebUrl { get; set; }

    /// <summary>The owner's own pictures, in the order they were added.</summary>
    public IReadOnlyList<Guid> Keys { get; private set; }

    /// <summary>The own picture chosen as thumbnail. Empty when that is <see cref="WebUrl"/>.</summary>
    public Guid? ThumbnailKey { get; set; }

    /// <summary>
    /// The own picture that represents the item: the chosen one, or the first when nothing was chosen and there is no
    /// thumbnail URL either. Empty when <see cref="WebUrl"/> does.
    /// </summary>
    public Guid? ShownKey => ThumbnailKey ?? (HasWebUrl || Keys.Count == 0 ? null : Keys[0]);

    /// <summary>The URL of the picture that represents the item. Empty when it has none at all.</summary>
    public string? ThumbnailUrl => ShownKey is { } key ? UrlOf(key) : WebUrl;

    public bool HasWebUrl => !string.IsNullOrWhiteSpace(WebUrl);

    /// <summary>All pictures in the order they are shown: the one at <see cref="WebUrl"/>, then the owner's own.</summary>
    public IReadOnlyList<ShownPicture> All
    {
        get
        {
            var pictures = Keys.Select((key, i) => new ShownPicture(key, UrlOf(key), "Own photo", $"own picture {i + 1}"));
            return HasWebUrl
                ? [new ShownPicture(null, WebUrl!, "Web", "the Web picture"), .. pictures]
                : [.. pictures];
        }
    }

    public string UrlOf(Guid pictureKey) => _newPictures.TryGetValue(pictureKey, out var picture)
        ? picture.Url
        : PicturesApiService.UrlOf(ItemType, ItemKey!.Value, pictureKey);

    // ---- Changes that are not saved yet ----

    /// <summary>Done once all pictures chosen so far are in <see cref="Keys"/>: making them smaller takes a moment.</summary>
    public Task Adding { get; set; } = Task.CompletedTask;

    /// <summary>The new pictures, in the order they were added.</summary>
    public IReadOnlyList<NewPicture> Added => AddedKeys.ConvertAll(key => _newPictures[key]);

    private List<Guid> AddedKeys => Keys.Where(_newPictures.ContainsKey).ToList();

    /// <returns>A key for the picture until it is saved; it gets another one then.</returns>
    public Guid Add(NewPicture picture)
    {
        var key = Guid.NewGuid();
        _newPictures.Add(key, picture);
        Keys = [.. Keys, key];
        return key;
    }

    /// <summary>Deletes one of the owner's own pictures. When it was the thumbnail, <see cref="WebUrl"/> is again.</summary>
    public void Delete(Guid key)
    {
        _newPictures.Remove(key);
        Keys = Keys.Where(k => k != key).ToList();
        if (ThumbnailKey == key)
            ThumbnailKey = null;
    }

    /// <summary>The position in <see cref="Added"/> of the picture chosen as thumbnail. Empty when it isn't a new one.</summary>
    public int? AddedThumbnailIndex => ThumbnailKey is { } key && _newPictures.ContainsKey(key) ? AddedKeys.IndexOf(key) : null;

    /// <summary>What was changed about a saved item's pictures; the ones in <see cref="Added"/> are sent along.</summary>
    public PictureChangesRequest ToRequest() => new()
    {
        Deleted = _savedKeys.Except(Keys).ToList(),
        Thumbnail = ThumbnailKey == _savedThumbnailKey ? null
            : AddedThumbnailIndex is { } index ? new() { AddedIndex = index }
            : new() { PictureKey = ThumbnailKey }
    };

    public static ItemPicturesModel ForNew(CollectionItemType itemType) => new(itemType, null, null, [], null);

    public static ItemPicturesModel From(GetMyProductsResponse product) =>
        new(CollectionItemType.Product, product.Key, product.ThumbnailUrl, product.PictureKeys, product.ThumbnailPictureKey);

    public static ItemPicturesModel From(GetMyToolsResponse tool) =>
        new(CollectionItemType.Tool, tool.Key, tool.ThumbnailUrl, tool.PictureKeys, tool.ThumbnailPictureKey);
}
