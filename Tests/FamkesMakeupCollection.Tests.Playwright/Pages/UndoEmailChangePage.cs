namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page behind the link in the email to an old address, to put that address back.</summary>
public sealed class UndoEmailChangePage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    public Task OpenAsync(string link) => page.GotoAsync(link);

    public async Task SubmitAsync(string password, string? confirmPassword = null)
    {
        await Form.FillAsync("New password (at least 10 characters)", password);
        await Form.FillAsync("Confirm password", confirmPassword ?? password);
        await Form.Button("Get account back").ClickAsync();
    }
}
