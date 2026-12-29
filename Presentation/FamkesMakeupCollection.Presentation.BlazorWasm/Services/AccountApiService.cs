using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>AccountController</c> (<c>api/account</c>).</summary>
public sealed class AccountApiService(HttpClient http, NavigationManager navigation) : ApiServiceBase(http, navigation)
{
    /// <summary>Who is signed in; <c>null</c> when nobody is.</summary>
    public Task<GetCurrentUserResponse?> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        GetOrDefaultWhenSignedOutAsync<GetCurrentUserResponse>("api/account/me", cancellationToken);

    /// <summary>What the user can change about their account.</summary>
    public Task<GetMyProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken = default) =>
        GetAsync<GetMyProfileResponse>("api/account/profile", cancellationToken);

    public Task ChangeNameAsync(ChangeNameRequest request, CancellationToken cancellationToken = default) =>
        PutAsync("api/account/name", request, cancellationToken);

    public Task ChangePreferencesAsync(ChangePreferencesRequest request, CancellationToken cancellationToken = default) =>
        PutAsync("api/account/preferences", request, cancellationToken);

    /// <summary>Has a link emailed to confirm another email address; the old one stays until then.</summary>
    public Task ChangeEmailAsync(ChangeEmailRequest request, CancellationToken cancellationToken = default) =>
        PutAsync("api/account/email", request, cancellationToken);

    /// <summary>Changes the password, which signs the user out everywhere else.</summary>
    public Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
        PutAsync("api/account/password", request, cancellationToken);

    /// <summary>Removes the login cookie.</summary>
    public Task LogoutAsync(CancellationToken cancellationToken = default) =>
        PostAsync("api/account/logout", cancellationToken);
}
