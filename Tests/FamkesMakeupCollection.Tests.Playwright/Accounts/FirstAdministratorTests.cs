using System.Text.RegularExpressions;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

/// <summary>Uses an app of its own: the one all tests share soon has administrators.</summary>
public sealed partial class FirstAdministratorTests : PlaywrightTest
{
    private readonly AppServer _newApp;

    public FirstAdministratorTests(TestEnvironment environment) : base(environment)
    {
        _newApp = new AppServer(environment.Catalog, environment.OpenBeautyFacts, environment.MakeupApi, environment.Resend);
    }

    public override async ValueTask InitializeAsync()
    {
        _newApp.StartServer();
        await base.InitializeAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _newApp.DisposeAsync();
        }
    }

    [Fact]
    public async Task Register_WithTheLinkFromTheLogs_MakesAnAdministrator()
    {
        var account = new NewAccount();
        var registerPage = new RegisterPage(Page);
        await registerPage.OpenAsync(_newApp.BaseUrl + InvitePathInTheLogs());
        await Expect(Page.GetByText("This is the first account: it will be the administrator, who can invite others.")).ToBeVisibleAsync();

        await registerPage.SubmitAsync(account);
        var email = await Environment.Resend.WaitForEmailToAsync(account.Email);
        await new ConfirmEmailPage(Page).ConfirmAsync(_newApp.BaseUrl + email.LinkPath);
        await new SignInPage(Page).SubmitAsync(account.Email, account.Password);
        await new MenuElement(Page).Link("Admin").ClickAsync();

        await Expect(new AdminPage(Page).User(account.Email)).ToContainTextAsync("Administrator");
    }

    /// <summary>Without the address: the server logs an IP address, and the browser uses "localhost".</summary>
    private string InvitePathInTheLogs() =>
        _newApp.Logs.Messages.Select(message => InvitePath().Match(message)).Single(match => match.Success).Value;

    [GeneratedRegex(@"/account/register/\S+")]
    private static partial Regex InvitePath();
}
