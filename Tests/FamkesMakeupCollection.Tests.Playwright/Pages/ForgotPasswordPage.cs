namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page to ask for a link to choose a new password.</summary>
public sealed class ForgotPasswordPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    /// <summary>What happens next, once the form was sent.</summary>
    public ILocator Confirmation => page.GetByRole(AriaRole.Status);

    public Task OpenAsync() => page.GotoAsync("/account/forgot-password");

    public async Task SubmitAsync(string email)
    {
        await Form.FillAsync("Email", email);
        await Form.Button("Email me a link").ClickAsync();
    }
}
