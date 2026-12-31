using Microsoft.AspNetCore.Components;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>ToolsController</c> (<c>api/tools</c>).</summary>
public sealed class ToolsApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>The tools in the open collection.</summary>
    public Task<IReadOnlyList<GetMyToolsResponse>> GetMyToolsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyToolsResponse>>(collection.Link("api/tools"), cancellationToken);

    /// <summary>Adds it to the open collection.</summary>
    public Task<AddItemResponse> AddToolAsync(AddToolRequest request, IReadOnlyList<NewPicture> pictures, CancellationToken cancellationToken = default) =>
        PostWithPicturesAsync<AddToolRequest, AddItemResponse>(collection.Link("api/tools"), request, pictures, cancellationToken);

    public Task UpdateToolAsync(Guid key, UpdateToolRequest request, IReadOnlyList<NewPicture> pictures,
        CancellationToken cancellationToken = default) =>
        PutWithPicturesAsync($"api/tools/{key}", request, pictures, cancellationToken);

    public Task DeleteToolAsync(Guid key, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/tools/{key}", cancellationToken);

    public Task AcquireToolAsync(Guid key, AcquireItemRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"api/tools/{key}/acquire", request, cancellationToken);
}
