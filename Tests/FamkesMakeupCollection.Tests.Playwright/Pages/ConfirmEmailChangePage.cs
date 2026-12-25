namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page behind the link in an email, to confirm the new email address of an account.</summary>
public sealed class ConfirmEmailChangePage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    /// <summary>Why the address was not confirmed.</summary>
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    /// <summary>Goes back to the app, once the address is confirmed.</summary>
    public ILocator BackLink => page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Back to your profile", Exact = true });

    public Task OpenAsync(string link) => page.GotoAsync(link);

    public Task SubmitAsync() => Form.Button("Confirm email address").ClickAsync();
}
