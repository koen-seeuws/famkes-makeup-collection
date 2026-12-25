using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using FamkesMakeupCollection.Infrastructure.Identity;

namespace FamkesMakeupCollection.Presentation.Server.Security;

/// <summary>
/// Keeps somebody signed in on this device after they changed their password or email address, which signs them out
/// everywhere else.
/// </summary>
public sealed class LoginCookie
{
    private readonly IServiceScopeFactory _scopeFactory;

    public LoginCookie(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    /// <summary>Replaces the login cookie of the current request by one that matches the changed account.</summary>
    public async Task RenewAsync(ClaimsPrincipal signedInUser)
    {
        // In a scope of its own: checking the old cookie may have read the account in this one, before it was changed.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<AppUser>>();

        if (await signInManager.UserManager.GetUserAsync(signedInUser) is { } account)
            await signInManager.RefreshSignInAsync(account);
    }
}
