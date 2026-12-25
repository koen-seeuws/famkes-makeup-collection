using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

/// <summary>Changing your own name, email address and password.</summary>
public sealed class ProfileTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private const string NewPassword = "staple battery horse";

    private MenuElement Menu => new(Page);
    private ProfilePage ProfilePage => new(Page);
    private ConfirmEmailChangePage ConfirmPage => new(Page);
    private UndoEmailChangePage UndoPage => new(Page);
    private SignInPage SignInPage => new(Page);

    [Fact]
    public async Task UserName_LeadsToTheProfile()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/products");

        await Menu.UserName.ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync("Profile");
        await Expect(ProfilePage.Name.Field("First name")).ToHaveValueAsync("Emma");
        await Expect(ProfilePage.Email.Root.GetByText($"You sign in with {user.Email}.")).ToBeVisibleAsync();
    }

    // ---- Name ----

    [Fact]
    public async Task ChangeName_ShowsTheNewNameRightAwayAndAfterReloading()
    {
        await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangeNameAsync("Julie", "Peeters");

        await App.ExpectMessageAsync("Your name is changed.");
        await Expect(Menu.UserName).ToHaveTextAsync("Julie Peeters");
        await App.OpenAsync("/profile");
        await Expect(Menu.UserName).ToHaveTextAsync("Julie Peeters");
        await Expect(ProfilePage.Name.Field("Last name")).ToHaveValueAsync("Peeters");
    }

    [Fact]
    public async Task ChangeName_WithoutAName_SaysWhatIsMissing()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangeNameAsync("", "");

        await Expect(ProfilePage.Name.Root.GetByText("Enter your first name.")).ToBeVisibleAsync();
        await Expect(ProfilePage.Name.Root.GetByText("Enter your last name.")).ToBeVisibleAsync();
        await Expect(ProfilePage.Name.Field("First name")).ToBeFocusedAsync();
        await Expect(Menu.UserName).ToHaveTextAsync(user.Name);
    }

    // ---- Email address ----

    [Fact]
    public async Task ChangeEmail_WorksOnceTheNewAddressIsConfirmed()
    {
        var user = await SignInAsync();
        var newEmail = $"new.{user.Email}";
        await App.OpenAsync("/profile");

        await ProfilePage.ChangeEmailAsync(newEmail, TestUser.Password);

        await App.ExpectMessageAsync($"We emailed a link to {newEmail}.");
        await Expect(ProfilePage.Unconfirmed).ToContainTextAsync($"We emailed a link to {newEmail}. Open it within 24 hours");
        await Expect(ProfilePage.Email.Field("Current password")).ToHaveValueAsync("");
        await App.OpenAsync("/profile");
        await Expect(ProfilePage.Unconfirmed).ToContainTextAsync(newEmail);
        await Expect(ProfilePage.Email.Root.GetByText($"You sign in with {user.Email}.")).ToBeVisibleAsync();

        var email = await Environment.Resend.WaitForEmailToAsync(newEmail);
        email.Subject.Should().Be("Confirm your new email address for Famke's Makeup Collection");
        await ConfirmPage.OpenAsync(email.LinkPath);
        await Expect(Page).ToHaveTitleAsync("Confirm your new email address · Famke's Makeup Collection");
        await Expect(Page.GetByText($"From then on you sign in with {newEmail}.")).ToBeVisibleAsync();
        await ConfirmPage.SubmitAsync();

        await Expect(ConfirmPage.Heading).ToHaveTextAsync("Email address changed");
        await Expect(Page.GetByText($"From now on you sign in with {newEmail}.")).ToBeVisibleAsync();
        await ExpectLoginCookieToMatchTheAccountAsync();
        (await Environment.Resend.WaitForEmailToAsync(user.Email)).Subject.Should().Be("Your email address for Famke's Makeup Collection was changed");
        await ConfirmPage.BackLink.ClickAsync();
        await Expect(App.Heading).ToHaveTextAsync("Profile");
        await Expect(ProfilePage.Email.Root.GetByText($"You sign in with {newEmail}.")).ToBeVisibleAsync();
        await Expect(ProfilePage.Unconfirmed).ToBeHiddenAsync();

        await SignInAgainAsync(user.Email, TestUser.Password);
        await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
        await SignInAgainAsync(newEmail, TestUser.Password);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    /// <summary>E.g. on a phone where they aren't signed in yet.</summary>
    [Fact]
    public async Task ConfirmingEmail_WhileSignedOut_AsksToSignInFirst()
    {
        var (user, link) = await AskForNewEmailAsync();
        await Context.ClearCookiesAsync();

        await ConfirmPage.OpenAsync(link);
        await SignInPage.ExpectAskedForAsync(link);
        await SignInPage.SubmitAsync(user.Email, TestUser.Password);
        await ConfirmPage.SubmitAsync();

        await Expect(ConfirmPage.Heading).ToHaveTextAsync("Email address changed");
    }

    /// <summary>With a typo, the link ends up with somebody else, who must not get the account with it.</summary>
    [Fact]
    public async Task ConfirmingEmail_OfSomebodyElse_IsNotPossible()
    {
        var (_, link) = await AskForNewEmailAsync();
        var other = await SignInAsync("Sofie");

        await ConfirmPage.OpenAsync(link);

        await Expect(ConfirmPage.Heading).ToHaveTextAsync("Link not valid");
        await Expect(Page.GetByText($"You're signed in as {other.Email}.")).ToBeVisibleAsync();
        await Expect(ConfirmPage.Form.Root).ToBeHiddenAsync();
    }

    /// <summary>Whoever was signed in with the old password can't take the account back with an email address of theirs.</summary>
    [Fact]
    public async Task ConfirmingEmail_AfterThePasswordWasChangedElsewhere_AsksToSignInFirst()
    {
        var (user, link) = await AskForNewEmailAsync();
        await ConfirmPage.OpenAsync(link);
        await WithAccountAsync(user.Email, (users, account) => users.ChangePasswordAsync(account, TestUser.Password, NewPassword));

        await ConfirmPage.SubmitAsync();

        await SignInPage.ExpectAskedForAsync(link);
        (await WithAccountAsync(user.Email, (_, account) => Task.FromResult(account.Email))).Should().Be(user.Email);
    }

    /// <summary>E.g. with the page open in two tabs.</summary>
    [Fact]
    public async Task ConfirmingEmail_Twice_IsRefusedWithAnError()
    {
        var (_, link) = await AskForNewEmailAsync();
        var otherTab = await Context.NewPageAsync();
        await otherTab.GotoAsync(link);
        await ConfirmPage.OpenAsync(link);
        await ConfirmPage.SubmitAsync();
        await Expect(ConfirmPage.Heading).ToHaveTextAsync("Email address changed");

        var otherPage = new ConfirmEmailChangePage(otherTab);
        await otherPage.SubmitAsync();

        await Expect(otherPage.Error).ToHaveTextAsync("This link is invalid, has expired or has already been used.");
    }

    /// <summary>Somebody else who knows the password changed it.</summary>
    [Fact]
    public async Task UndoingAnEmailChange_GivesTheAccountBackWithANewPassword()
    {
        var (user, link) = await AskForNewEmailAsync();
        await WithAccountAsync(user.Email, (users, account) =>
        {
            account.EmailConfirmed = true;
            return users.UpdateAsync(account);
        });
        await ConfirmPage.OpenAsync(link);
        await ConfirmPage.SubmitAsync();
        await Expect(ConfirmPage.Heading).ToHaveTextAsync("Email address changed");

        var undoLink = (await Environment.Resend.WaitForEmailToAsync(user.Email)).LinkPath;
        await Context.ClearCookiesAsync();
        await UndoPage.OpenAsync(undoLink);
        await Expect(UndoPage.Heading).ToHaveTextAsync("Get your account back");
        await Expect(Page.GetByText($"Your account gets the email address {user.Email} again.")).ToBeVisibleAsync();
        await UndoPage.SubmitAsync(NewPassword, "staple battery");
        await Expect(UndoPage.Form.Root.GetByText("The passwords don't match.")).ToBeVisibleAsync();
        await UndoPage.SubmitAsync(NewPassword);

        await Expect(SignInPage.Notice).ToContainTextAsync("You have your old email address back.");
        await SignInPage.SubmitAsync($"new.{user.Email}", TestUser.Password);
        await Expect(SignInPage.Error).ToBeVisibleAsync();
        await SignInAgainAsync(user.Email, NewPassword);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");

        await UndoPage.OpenAsync(undoLink);
        await Expect(UndoPage.Heading).ToHaveTextAsync("Link not valid");
        await Expect(UndoPage.Form.Root).ToBeHiddenAsync();
    }

    [Fact]
    public async Task ChangeEmail_ThatIsRefused_SaysWhyAndKeepsWhatWasFilledIn()
    {
        var other = await CreateUserAsync("Lotte");
        var user = await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangeEmailAsync($"new.{user.Email}", NewPassword);
        await App.ExpectMessageAsync("Your current password is not right.");
        await ProfilePage.ChangeEmailAsync(other.Email, TestUser.Password);
        await App.ExpectMessageAsync("Somebody already has an account with this email address.");
        await ProfilePage.ChangeEmailAsync($"{FakeResendServer.RefusedRecipient}{user.Email}", TestUser.Password);
        await App.ExpectMessageAsync("We could not send an email to that address");

        await Expect(ProfilePage.Email.Field("New email address")).ToHaveValueAsync($"{FakeResendServer.RefusedRecipient}{user.Email}");
        await Expect(ProfilePage.Unconfirmed).ToBeHiddenAsync();
        Environment.Resend.EmailsTo($"new.{user.Email}").Should().BeEmpty();
    }

    // ---- Password ----

    [Fact]
    public async Task ChangePassword_KeepsTheUserSignedInHere()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangePasswordAsync(TestUser.Password, NewPassword);

        await App.ExpectMessageAsync("Your password is changed.");
        await Expect(ProfilePage.Password.Field("New password")).ToHaveValueAsync("");
        await ExpectLoginCookieToMatchTheAccountAsync();
        await SignInAgainAsync(user.Email, TestUser.Password);
        await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
        await SignInAgainAsync(user.Email, NewPassword);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    [Theory]
    [InlineData("", NewPassword, NewPassword, "Enter your current password.")]
    [InlineData(TestUser.Password, "too short", "too short", "Use at least 10 characters.")]
    [InlineData(TestUser.Password, NewPassword, "staple battery", "The passwords don't match.")]
    public async Task ChangePassword_WithAFieldThatIsNotRight_SaysWhy(string currentPassword, string newPassword,
        string confirmPassword, string expectedMessage)
    {
        await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangePasswordAsync(currentPassword, newPassword, confirmPassword);

        await Expect(ProfilePage.Password.Root.GetByText(expectedMessage)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ChangePassword_WithAWrongCurrentPassword_IsRefused()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/profile");

        await ProfilePage.ChangePasswordAsync("wrong horse battery", NewPassword);

        await App.ExpectMessageAsync("Your current password is not right.");
        (await WithAccountAsync(user.Email, (users, account) => users.CheckPasswordAsync(account, TestUser.Password))).Should().BeTrue();
    }

    /// <summary>Signs in, asks for another email address, and returns the link that is emailed to it.</summary>
    private async Task<(TestUser User, string Link)> AskForNewEmailAsync()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/profile");
        await ProfilePage.ChangeEmailAsync($"new.{user.Email}", TestUser.Password);
        // Until then the page is still loading, and would notice when a test signs the user out.
        await Expect(ProfilePage.Unconfirmed).ToBeVisibleAsync();
        return (user, (await Environment.Resend.WaitForEmailToAsync($"new.{user.Email}")).LinkPath);
    }

    private async Task SignInAgainAsync(string email, string password)
    {
        await Context.ClearCookiesAsync();
        await SignInPage.OpenAsync();
        await SignInPage.SubmitAsync(email, password);
    }

    /// <summary>
    /// The app only compares them every few minutes, and signs the user out when they don't match: that takes too long to
    /// wait for.
    /// </summary>
    private async Task ExpectLoginCookieToMatchTheAccountAsync()
    {
        await using var scope = Environment.App.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentityConstants.ApplicationScheme);
        var cookie = (await Context.CookiesAsync()).Single(c => c.Name == options.Cookie.Name);
        var signedIn = options.TicketDataFormat.Unprotect(cookie.Value)!.Principal;

        (await scope.ServiceProvider.GetRequiredService<SignInManager<AppUser>>().ValidateSecurityStampAsync(signedIn)).Should().NotBeNull();
    }

    private async Task<T> WithAccountAsync<T>(string email, Func<UserManager<AppUser>, AppUser, Task<T>> action)
    {
        await using var scope = Environment.App.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await action(users, (await users.FindByEmailAsync(email))!);
    }
}
