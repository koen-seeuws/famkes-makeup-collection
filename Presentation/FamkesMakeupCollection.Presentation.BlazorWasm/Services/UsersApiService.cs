using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>UsersController</c> (<c>api/users</c>); administrators only.</summary>
public sealed class UsersApiService(HttpClient http, NavigationManager navigation) : ApiServiceBase(http, navigation)
{
    public Task<IReadOnlyList<GetUsersResponse>> GetUsersAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetUsersResponse>>("api/users", cancellationToken);
}
