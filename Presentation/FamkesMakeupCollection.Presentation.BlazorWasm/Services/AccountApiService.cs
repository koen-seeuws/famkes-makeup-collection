using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>AccountController</c> (<c>api/account</c>).</summary>
public sealed class AccountApiService(HttpClient http, NavigationManager navigation) : ApiServiceBase(http, navigation)
{
    /// <summary>Who is signed in; <c>null</c> when nobody is.</summary>
    public Task<GetCurrentUserResponse?> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        GetOrDefaultWhenSignedOutAsync<GetCurrentUserResponse>("api/account/me", cancellationToken);

    /// <summary>Removes the login cookie.</summary>
    public Task LogoutAsync(CancellationToken cancellationToken = default) =>
        PostAsync("api/account/logout", cancellationToken);
}
