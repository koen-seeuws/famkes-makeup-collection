namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where a user changes their own name, email address, password and preferences.</summary>
public sealed class ProfilePage(IPage page)
{
    public FormElement Name => new(page.Locator("#name"));

    public FormElement Email => new(page.Locator("#email"));

    public FormElement Password => new(page.Locator("#password"));

    /// <summary>Whether every word in the name of an item gets a capital letter.</summary>
    public ILocator CapitaliseNames => new FormElement(page.Locator("#preferences")).Field("Capitalise names");

    /// <summary>That a new email address still has to be confirmed.</summary>
    public ILocator Unconfirmed => Email.Root.GetByRole(AriaRole.Status);

    public async Task ChangeNameAsync(string firstName, string lastName)
    {
        await Name.FillAsync("First name", firstName);
        await Name.FillAsync("Last name", lastName);
        await Name.Button("Save name").ClickAsync();
    }

    public async Task ChangeEmailAsync(string email, string password)
    {
        await Email.FillAsync("New email address", email);
        await Email.FillAsync("Current password", password);
        await Email.Button("Change email address").ClickAsync();
    }

    public async Task ChangePasswordAsync(string currentPassword, string newPassword, string? confirmPassword = null)
    {
        await Password.FillAsync("Current password", currentPassword);
        await Password.FillAsync("New password", newPassword);
        await Password.FillAsync("Confirm new password", confirmPassword ?? newPassword);
        await Password.Button("Change password").ClickAsync();
    }
}
