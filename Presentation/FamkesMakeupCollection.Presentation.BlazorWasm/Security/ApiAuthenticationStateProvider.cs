using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Security;

/// <summary>
/// Asks the API once who is signed in (from the login cookie), and keeps <see cref="CurrentUser"/> up to date.
/// </summary>
/// <remarks>
/// The server already sends visitors who aren't signed in to the sign-in page before the app loads; a login cookie that
/// expires while the app is open makes the API reply 401, after which the services send the user to sign in again.
/// </remarks>
public sealed class ApiAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly AccountApiService _accountApi;
    private readonly CurrentUser _currentUser;
    private Task<AuthenticationState>? _state;

    public ApiAuthenticationStateProvider(AccountApiService accountApi, CurrentUser currentUser)
    {
        _accountApi = accountApi;
        _currentUser = currentUser;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    private async Task<AuthenticationState> LoadAsync()
    {
        var user = await _accountApi.GetCurrentUserAsync();
        _currentUser.Set(user);
        if (user is null)
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email)
        ];
        if (user.IsAdmin)
            claims.Add(new Claim(ClaimTypes.Role, Roles.Admin));

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Cookie")));
    }
}
