using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>FinishesController</c> (<c>api/finishes</c>).</summary>
public sealed class FinishesApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>The finishes in the open collection, by name.</summary>
    public Task<IReadOnlyList<GetMyFinishesResponse>> GetMyFinishesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyFinishesResponse>>(collection.Link("api/finishes"), cancellationToken);

    /// <summary>Adds it to the user's own collection.</summary>
    public Task AddFinishAsync(AddFinishRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/finishes", request, cancellationToken);

    public Task RenameFinishAsync(Guid key, RenameFinishRequest request, CancellationToken cancellationToken = default) =>
        PutAsync($"api/finishes/{key}", request, cancellationToken);

    public Task DeleteFinishAsync(Guid key, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/finishes/{key}", cancellationToken);
}
