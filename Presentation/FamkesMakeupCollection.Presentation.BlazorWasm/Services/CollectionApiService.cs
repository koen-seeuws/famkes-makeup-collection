using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>CollectionController</c> (<c>api/collection</c> and <c>api/collections</c>).</summary>
public sealed class CollectionApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>Figures about the open collection.</summary>
    public Task<GetMyCollectionSummaryResponse> GetMyCollectionSummaryAsync(CancellationToken cancellationToken = default) =>
        GetAsync<GetMyCollectionSummaryResponse>(collection.Link("api/collection/summary"), cancellationToken);

    /// <summary>The collections the user can open: their own first, then the ones that are shared with them.</summary>
    public Task<IReadOnlyList<GetMyCollectionsResponse>> GetMyCollectionsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyCollectionsResponse>>("api/collections", cancellationToken);

    /// <summary>Gives up the user's access to a collection that is shared with them.</summary>
    public Task LeaveCollectionAsync(string collectionKey, CancellationToken cancellationToken = default) =>
        PostAsync($"api/collections/{Escape(collectionKey)}/leave", cancellationToken);

    /// <summary>Who the user shares their own collection with.</summary>
    public Task<IReadOnlyList<GetCollectionMembersResponse>> GetCollectionMembersAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetCollectionMembersResponse>>("api/collection/members", cancellationToken);

    /// <summary>Shares the user's own collection with somebody.</summary>
    public Task ShareCollectionAsync(ShareCollectionRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/collection/members", request, cancellationToken);

    public Task ChangeMemberRoleAsync(string userId, ChangeMemberRoleRequest request, CancellationToken cancellationToken = default) =>
        PutAsync($"api/collection/members/{Escape(userId)}", request, cancellationToken);

    public Task StopSharingCollectionAsync(string userId, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/collection/members/{Escape(userId)}", cancellationToken);
}
