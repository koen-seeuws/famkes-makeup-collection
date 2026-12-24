using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page behind an invite link, to create an account.</summary>
public sealed class RegisterPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Level = 1 });

    public FormElement Form => new(page.Locator(".account-form"));

    /// <summary>Why no account was created, apart from what is wrong with a single field.</summary>
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    /// <summary>That there is an email with a link to confirm the address: either just now, or from signing up before.</summary>
    public ILocator Confirmation => page.GetByRole(AriaRole.Status);

    public ILocator SignUpAgainLink =>
        page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Sign up again with the right one" });

    public Task OpenAsync(string inviteLink) => page.GotoAsync(inviteLink);

    public async Task SubmitAsync(NewAccount account)
    {
        await Form.FillAsync("First name", account.FirstName);
        await Form.FillAsync("Last name", account.LastName);
        await Form.FillAsync("Email (you sign in with it)", account.Email);
        await Form.FillAsync("Password (at least 10 characters)", account.Password);
        await Form.FillAsync("Confirm password", account.ConfirmPassword);
        await Form.Button("Create account").ClickAsync();
    }

    public async Task ExpectInviteNotValidAsync()
    {
        await Expect(Heading).ToHaveTextAsync("Invite not valid");
        await Expect(Form.Root).ToBeHiddenAsync();
    }
}

/// <summary>What somebody fills in to create an account. Without changes it is valid, and nobody else has it.</summary>
public sealed record NewAccount
{
    private readonly string _id = Guid.NewGuid().ToString("N")[..12];

    public NewAccount()
    {
        LastName = _id;
        Email = $"lotte.{_id}@example.com";
    }

    public string FirstName { get; init; } = "Lotte";
    public string LastName { get; init; }
    public string Email { get; init; }
    public string Password { get; init; } = TestUser.Password;
    public string ConfirmPassword { get; init; } = TestUser.Password;

    public string Name => $"{FirstName} {LastName}";
}
