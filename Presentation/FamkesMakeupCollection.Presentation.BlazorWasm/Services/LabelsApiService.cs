using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>LabelsController</c> (<c>api/labels</c>).</summary>
public sealed class LabelsApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>The labels in the open collection, by name.</summary>
    public Task<IReadOnlyList<GetMyLabelsResponse>> GetMyLabelsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyLabelsResponse>>(collection.Link("api/labels"), cancellationToken);

    /// <summary>Adds it to the user's own collection.</summary>
    public Task AddLabelAsync(AddLabelRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/labels", request, cancellationToken);

    public Task RenameLabelAsync(Guid key, RenameLabelRequest request, CancellationToken cancellationToken = default) =>
        PutAsync($"api/labels/{key}", request, cancellationToken);

    public Task DeleteLabelAsync(Guid key, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/labels/{key}", cancellationToken);
}
