using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page to sign in, which the server shows without starting the app in the browser.</summary>
public sealed class SignInPage(IPage page)
{
    /// <summary>Why signing in failed, whatever the reason: so nobody can find out who has an account.</summary>
    public const string Refused = "The email address or password is not right. After five failed attempts, wait five minutes before trying again.";

    private const string Path = "/account/login";

    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Sign in", Exact = true });

    public FormElement Form => new(page.Locator(".account-form"));

    public ILocator ForgotPasswordLink =>
        page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Forgot your password?", Exact = true });

    /// <summary>That the password was changed or the email address confirmed, for somebody who just did that.</summary>
    public ILocator Notice => page.GetByRole(AriaRole.Status);

    public ILocator Error => page.GetByRole(AriaRole.Alert);

    /// <param name="returnUrl">The page to go to after signing in.</param>
    public Task OpenAsync(string? returnUrl = null) => page.GotoAsync(returnUrl is null ? Path : PathWith(returnUrl));

    /// <summary>Opens the page of another app than the one all tests share.</summary>
    public Task OpenAsync(AppServer app) => page.GotoAsync(app.BaseUrl + Path);

    public async Task SubmitAsync(string email, string password)
    {
        await Form.FillAsync("Email", email);
        await Form.FillAsync("Password", password);
        await Form.Button("Sign in").ClickAsync();
    }

    /// <summary>Checks that somebody who opened this page of the app has to sign in first.</summary>
    public async Task ExpectAskedForAsync(string returnUrl)
    {
        await Expect(Heading).ToBeVisibleAsync();
        // The server and the app in the browser write the parameter's name differently.
        await Expect(page).ToHaveURLAsync(PathWith(returnUrl), new PageAssertionsToHaveURLOptions { IgnoreCase = true });
    }

    private static string PathWith(string returnUrl) => $"{Path}?ReturnUrl={Uri.EscapeDataString(returnUrl)}";
}
