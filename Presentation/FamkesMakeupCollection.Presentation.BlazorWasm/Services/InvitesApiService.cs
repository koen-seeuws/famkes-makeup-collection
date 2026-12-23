using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>InvitesController</c> (<c>api/invites</c>); administrators only.</summary>
public sealed class InvitesApiService(HttpClient http, NavigationManager navigation) : ApiServiceBase(http, navigation)
{
    public Task<IReadOnlyList<GetInvitesResponse>> GetInvitesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetInvitesResponse>>("api/invites", cancellationToken);

    public Task<CreateInviteResponse> CreateInviteAsync(CreateInviteRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<CreateInviteRequest, CreateInviteResponse>("api/invites", request, cancellationToken);

    public Task RevokeInviteAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/invites/{id}", cancellationToken);
}
