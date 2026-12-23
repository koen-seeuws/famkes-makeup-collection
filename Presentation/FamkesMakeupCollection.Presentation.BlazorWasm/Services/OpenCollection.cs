using System.Web;
using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>
/// The collection the pages show: the user's own, or one that is shared with them. Which one is in the address
/// (<c>/products?collection=...</c>), so it survives a refresh and can be bookmarked.
/// </summary>
public sealed class OpenCollection
{
    private const string QueryParameter = "collection";

    private readonly NavigationManager _navigation;

    public OpenCollection(NavigationManager navigation)
    {
        _navigation = navigation;
    }

    /// <summary>The collections the user can open, their own first. Empty until they are loaded.</summary>
    public IReadOnlyList<GetMyCollectionsResponse> All { get; private set; } = [];

    /// <summary>Raised when the user can open other collections than before.</summary>
    public event Action? Changed;

    /// <summary>The key of somebody else's collection. Empty for the user's own.</summary>
    public string? Key =>
        HttpUtility.ParseQueryString(_navigation.ToAbsoluteUri(_navigation.Uri).Query)[QueryParameter] is { Length: > 0 } key
        && Find(key)?.Role != CollectionRole.Owner
            ? key
            : null;

    public bool IsOwn => Key is null;

    /// <summary>What the user may do with it. Empty when it is not shared with them, or while that is not known yet.</summary>
    public CollectionRole? Role => Key is { } key ? Find(key)?.Role : CollectionRole.Owner;

    public string? OwnerName => Key is { } key ? Find(key)?.OwnerName : null;

    public bool CanEdit => Role is CollectionRole.Editor or CollectionRole.Owner;

    /// <summary>The server leaves out prices and notes for somebody who may only look.</summary>
    public bool SeesPricesAndNotes => Role is CollectionRole.Editor or CollectionRole.Owner;

    /// <summary>Raised when the open collection turns out not to be shared any more: the collections have to be loaded again.</summary>
    public event Action? AccessInDoubt;

    /// <summary>For when the server no longer gives what is in the open collection.</summary>
    public void CheckAccess() => AccessInDoubt?.Invoke();

    public void SetAll(IReadOnlyList<GetMyCollectionsResponse> collections)
    {
        All = collections;
        Changed?.Invoke();
    }

    /// <summary>A link within the app, or to the API, that keeps the same collection open.</summary>
    /// <param name="url">Can have a query string, e.g. to filter a page.</param>
    public string Link(string url) => Link(url, Key);

    /// <param name="url">Can have a query string, e.g. to filter a page.</param>
    /// <param name="collectionKey">Empty for the user's own collection.</param>
    public static string Link(string url, string? collectionKey)
    {
        if (collectionKey is null)
            return url;

        // The collection comes first, so the menu still recognises a page that is filtered.
        var parts = url.Split('?', 2);
        return $"{parts[0]}?{QueryParameter}={Uri.EscapeDataString(collectionKey)}{(parts.Length > 1 ? $"&{parts[1]}" : "")}";
    }

    private GetMyCollectionsResponse? Find(string key) =>
        All.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
}
