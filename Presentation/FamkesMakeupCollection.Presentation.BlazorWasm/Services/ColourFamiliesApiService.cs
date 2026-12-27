using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>ColourFamiliesController</c> (<c>api/colour-families</c>).</summary>
public sealed class ColourFamiliesApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>The colour families in the open collection, by name.</summary>
    public Task<IReadOnlyList<GetMyColourFamiliesResponse>> GetMyColourFamiliesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyColourFamiliesResponse>>(collection.Link("api/colour-families"), cancellationToken);

    /// <summary>Adds it to the user's own collection.</summary>
    public Task AddColourFamilyAsync(AddColourFamilyRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/colour-families", request, cancellationToken);

    public Task RenameColourFamilyAsync(Guid key, RenameColourFamilyRequest request, CancellationToken cancellationToken = default) =>
        PutAsync($"api/colour-families/{key}", request, cancellationToken);

    public Task DeleteColourFamilyAsync(Guid key, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/colour-families/{key}", cancellationToken);
}
