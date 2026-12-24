using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

public static class InviteExtensions
{
    /// <summary>Creates an invite without going through the admin page, and returns its link.</summary>
    /// <param name="note">Who it is for: something unique, to find it back on the admin page.</param>
    /// <param name="validFor">A day by default; a negative time makes an invite that already expired.</param>
    /// <param name="emailedTo">
    /// Acts as if it was emailed to this address, which then doesn't have to be confirmed: the account is made right away.
    /// </param>
    public static async Task<string> CreateInviteAsync(this AppServer app, string? note = null, TimeSpan? validFor = null,
        string? emailedTo = null)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
        var invite = await accounts.CreateInviteAsync("tests", note, emailedTo, validFor ?? TimeSpan.FromDays(1), grantsAdmin: false);
        if (emailedTo is not null)
            await accounts.MarkInviteEmailedAsync(invite.Token);

        return $"{app.BaseUrl}/account/register/{invite.Token}";
    }
}
