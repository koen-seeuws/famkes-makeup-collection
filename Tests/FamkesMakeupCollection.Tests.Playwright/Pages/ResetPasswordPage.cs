namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page behind the link in an email, to choose a new password.</summary>
public sealed class ResetPasswordPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    /// <summary>Why the password was not changed, apart from what is wrong with a single field.</summary>
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    public Task OpenAsync(string link) => page.GotoAsync(link);

    public async Task SubmitAsync(string password, string? confirmPassword = null)
    {
        await Form.FillAsync("New password (at least 10 characters)", password);
        await Form.FillAsync("Confirm password", confirmPassword ?? password);
        await Form.Button("Change password").ClickAsync();
    }

    public async Task ExpectLinkNotValidAsync()
    {
        await Expect(Heading).ToHaveTextAsync("Link not valid");
        await Expect(Form.Root).ToBeHiddenAsync();
    }
}
