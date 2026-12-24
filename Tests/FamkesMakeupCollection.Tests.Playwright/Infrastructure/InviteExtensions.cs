using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

public static class InviteExtensions
{
    /// <summary>Creates an invite without going through the admin page, and returns its link.</summary>
    /// <param name="note">Who it is for: something unique, to find it back on the admin page.</param>
    /// <param name="validFor">A day by default; a negative time makes an invite that already expired.</param>
    public static async Task<string> CreateInviteAsync(this AppServer app, string? note = null, TimeSpan? validFor = null)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var invite = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateInviteAsync("tests", note, email: null, validFor ?? TimeSpan.FromDays(1), grantsAdmin: false);

        return $"{app.BaseUrl}/account/register/{invite.Token}";
    }
}
