using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class RegisterTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private RegisterPage RegisterPage => new(Page);

    [Fact]
    public async Task Register_WithAnInvite_CreatesAnAccountAndSignsIn()
    {
        var account = new NewAccount();
        await OpenInviteAsync(emailedTo: account.Email);
        await Expect(Page).ToHaveTitleAsync("Create your account · Famke's Makeup Collection");

        await RegisterPage.SubmitAsync(account);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        var menu = new MenuElement(Page);
        await Expect(menu.UserName).ToHaveTextAsync(account.Name);
        await Expect(menu.Link("Admin")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Register_CreatesAnAccountToSignInWithLater()
    {
        var account = new NewAccount();
        await OpenInviteAsync(emailedTo: account.Email);
        await RegisterPage.SubmitAsync(account);
        await Expect(Page.GetByText("Your collection is still empty")).ToBeVisibleAsync();
        await Context.ClearCookiesAsync();

        var signInPage = new SignInPage(Page);
        await signInPage.OpenAsync(returnUrl: "/products");
        await signInPage.SubmitAsync(account.Email, account.Password);

        await Expect(App.Heading).ToHaveTextAsync("Products");
    }

    [Fact]
    public async Task Register_WithNothingFilledIn_SaysWhatIsMissing()
    {
        await OpenInviteAsync();

        await RegisterPage.Form.Button("Create account").ClickAsync();

        foreach (var message in new[]
                 {
                     "Enter your first name.", "Enter your last name.", "Enter your email address.", "Choose a password.",
                     "Confirm your password."
                 })
            await Expect(RegisterPage.Form.Root.GetByText(message)).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("too short", "too short", "Use at least 10 characters.")]
    [InlineData("correct horse battery", "correct horse", "The passwords don't match.")]
    public async Task Register_WithAPasswordThatIsNotRight_SaysWhy(string password, string confirmPassword, string expectedMessage)
    {
        await OpenInviteAsync();

        await RegisterPage.SubmitAsync(new NewAccount { Password = password, ConfirmPassword = confirmPassword });

        await Expect(RegisterPage.Form.Root.GetByText(expectedMessage)).ToBeVisibleAsync();
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Create your account");
    }

    [Fact]
    public async Task Register_StartsInTheFirstField_AndGoesToTheFirstOneThatIsNotRight()
    {
        await OpenInviteAsync();
        await Expect(RegisterPage.Form.Field("First name")).ToBeFocusedAsync();

        await RegisterPage.SubmitAsync(new NewAccount { ConfirmPassword = "something else" });

        await Expect(RegisterPage.Form.Field("Confirm password")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Register_WithTheEmailOfSomebodyElse_IsRefused()
    {
        var other = await CreateUserAsync("Emma");
        var inviteLink = await OpenInviteAsync();

        await RegisterPage.SubmitAsync(new NewAccount { Email = other.Email });
        await Expect(RegisterPage.Error).ToHaveTextAsync($"Email '{other.Email}' is already taken.");
        await Expect(RegisterPage.Error).ToBeFocusedAsync();

        // The invite was not used up.
        await RegisterPage.OpenAsync(inviteLink);
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Create your account");
    }

    [Fact]
    public async Task Invite_ThatWasUsed_IsNotValid()
    {
        var account = new NewAccount();
        var inviteLink = await OpenInviteAsync(emailedTo: account.Email);
        await RegisterPage.SubmitAsync(account);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");

        await RegisterPage.OpenAsync(inviteLink);

        await RegisterPage.ExpectInviteNotValidAsync();
    }

    [Fact]
    public async Task Invite_ThatExpired_IsNotValid()
    {
        await RegisterPage.OpenAsync(await Environment.App.CreateInviteAsync(validFor: TimeSpan.FromMinutes(-1)));

        await RegisterPage.ExpectInviteNotValidAsync();
    }

    [Fact]
    public async Task Invite_ThatDoesNotExist_IsNotValidAndLeadsToSigningIn()
    {
        await RegisterPage.OpenAsync("/account/register/made-up");
        await RegisterPage.ExpectInviteNotValidAsync();

        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Go to sign in" }).ClickAsync();

        await Expect(new SignInPage(Page).Heading).ToBeVisibleAsync();
    }

    /// <summary>Opens the link of a new invite, and returns that link.</summary>
    /// <param name="emailedTo">Who then doesn't have to confirm their email address. See <see cref="ConfirmEmailTests"/>.</param>
    private async Task<string> OpenInviteAsync(string? emailedTo = null)
    {
        var link = await Environment.App.CreateInviteAsync(emailedTo: emailedTo);
        await RegisterPage.OpenAsync(link);
        return link;
    }
}
