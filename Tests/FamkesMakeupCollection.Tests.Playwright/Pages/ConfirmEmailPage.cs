namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page behind the link in an email, to confirm the address of somebody who signed up.</summary>
public sealed class ConfirmEmailPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    /// <summary>Why the address was not confirmed.</summary>
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    public Task OpenAsync(string link) => page.GotoAsync(link);

    public Task SubmitAsync() => Form.Button("Confirm email address").ClickAsync();

    /// <summary>Opens the link and confirms the address, which leads to the page to sign in.</summary>
    public async Task ConfirmAsync(string link)
    {
        await OpenAsync(link);
        await SubmitAsync();
        await Expect(new SignInPage(page).Notice).ToHaveTextAsync("Your email address is confirmed. You can sign in now.");
    }

    public async Task ExpectLinkNotValidAsync()
    {
        await Expect(Heading).ToHaveTextAsync("Link not valid");
        await Expect(Form.Root).ToBeHiddenAsync();
    }
}
