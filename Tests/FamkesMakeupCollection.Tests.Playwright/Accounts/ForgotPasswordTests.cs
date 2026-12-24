using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class ForgotPasswordTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private const string NewPassword = "staple battery horse";

    private SignInPage SignInPage => new(Page);
    private ForgotPasswordPage ForgotPasswordPage => new(Page);
    private ResetPasswordPage ResetPasswordPage => new(Page);

    [Fact]
    public async Task ForgottenPassword_IsChangedWithTheLinkFromTheEmail()
    {
        var user = await CreateUserAsync("Emma");
        await SignInPage.OpenAsync();
        await SignInPage.ForgotPasswordLink.ClickAsync();
        await Expect(ForgotPasswordPage.Heading).ToHaveTextAsync("Forgot your password?");
        await ForgotPasswordPage.SubmitAsync(user.Email);
        await Expect(ForgotPasswordPage.Heading).ToHaveTextAsync("Check your inbox");

        var email = await Environment.Resend.WaitForEmailToAsync(user.Email);
        email.Subject.Should().Be("Choose a new password for Famke's Makeup Collection");
        await ResetPasswordPage.OpenAsync(email.LinkPath);
        await Expect(Page.GetByText($"For your account with the email address {user.Email}.")).ToBeVisibleAsync();
        await ResetPasswordPage.SubmitAsync(NewPassword);

        await Expect(SignInPage.Notice).ToHaveTextAsync("Your password was changed. Sign in with the new one.");
        await SignInPage.SubmitAsync(user.Email, TestUser.Password);
        await Expect(SignInPage.Error).ToBeVisibleAsync();
        await SignInPage.OpenAsync();
        await SignInPage.SubmitAsync(user.Email, NewPassword);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    /// <summary>The reply is the same as for somebody with an account, so nobody can find out who has one.</summary>
    [Fact]
    public async Task UnknownEmail_GetsTheSameReplyButNoEmail()
    {
        var user = await CreateUserAsync("Emma");
        var unknown = $"nobody.{Guid.NewGuid():N}@example.com";
        await ForgotPasswordPage.OpenAsync();
        await ForgotPasswordPage.SubmitAsync(unknown);
        await Expect(ForgotPasswordPage.Heading).ToHaveTextAsync("Check your inbox");
        var reply = await ForgotPasswordPage.Confirmation.InnerTextAsync();

        await ForgotPasswordPage.OpenAsync();
        await ForgotPasswordPage.SubmitAsync(user.Email);
        await Expect(ForgotPasswordPage.Confirmation).ToHaveTextAsync(reply);

        // They are handled in order, so by now the other one would have arrived as well.
        await Environment.Resend.WaitForEmailToAsync(user.Email);
        Environment.Resend.EmailsTo(unknown).Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "Enter your email address.")]
    [InlineData("emma@", "Enter a valid email address.")]
    public async Task ForgotPassword_WithoutAnEmailAddress_SaysWhatIsMissing(string email, string expectedMessage)
    {
        await ForgotPasswordPage.OpenAsync();
        // The browser would check the address itself first.
        await ForgotPasswordPage.Form.Root.EvaluateAsync("form => form.noValidate = true");

        await ForgotPasswordPage.SubmitAsync(email);

        await Expect(ForgotPasswordPage.Form.Root.GetByText(expectedMessage)).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("too short", "too short", "Use at least 10 characters.")]
    [InlineData(NewPassword, "staple battery", "The passwords don't match.")]
    public async Task ResetPassword_WithAPasswordThatIsNotRight_SaysWhy(string password, string confirmPassword, string expectedMessage)
    {
        await ResetPasswordPage.OpenAsync(await AskForLinkAsync(await CreateUserAsync("Emma")));

        await ResetPasswordPage.SubmitAsync(password, confirmPassword);

        await Expect(ResetPasswordPage.Form.Root.GetByText(expectedMessage)).ToBeVisibleAsync();
        await Expect(ResetPasswordPage.Heading).ToHaveTextAsync("Choose a new password");
    }

    [Fact]
    public async Task Link_ThatWasUsed_IsNotValidAndLeadsToAskingForANewOne()
    {
        var link = await AskForLinkAsync(await CreateUserAsync("Emma"));
        await ResetPasswordPage.OpenAsync(link);
        await ResetPasswordPage.SubmitAsync(NewPassword);
        await Expect(SignInPage.Notice).ToBeVisibleAsync();

        await ResetPasswordPage.OpenAsync(link);
        await ResetPasswordPage.ExpectLinkNotValidAsync();
        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Ask for a new one" }).ClickAsync();

        await Expect(ForgotPasswordPage.Heading).ToHaveTextAsync("Forgot your password?");
    }

    /// <summary>E.g. with the page open in two tabs.</summary>
    [Fact]
    public async Task Link_UsedWhileThePageIsOpen_IsRefusedWithAnError()
    {
        var link = await AskForLinkAsync(await CreateUserAsync("Emma"));
        var otherTab = await Context.NewPageAsync();
        await otherTab.GotoAsync(link);
        await ResetPasswordPage.OpenAsync(link);
        await ResetPasswordPage.SubmitAsync(NewPassword);
        await Expect(SignInPage.Notice).ToBeVisibleAsync();

        var otherPage = new ResetPasswordPage(otherTab);
        await otherPage.SubmitAsync("another new password");

        await Expect(otherPage.Error).ToHaveTextAsync("This link is invalid, has expired or has already been used.");
    }

    [Fact]
    public async Task ResetPassword_WhileSignedIn_SignsOut()
    {
        var user = await SignInAsync();
        await ResetPasswordPage.OpenAsync(await AskForLinkAsync(user));

        await ResetPasswordPage.SubmitAsync(NewPassword);

        await Expect(SignInPage.Notice).ToBeVisibleAsync();
        await Page.GotoAsync("/products");
        await SignInPage.ExpectAskedForAsync("/products");
    }

    [Fact]
    public async Task ResendThatRefuses_IsLoggedAndNotShown()
    {
        var user = await CreateUserAsync(FakeResendServer.RefusedRecipient + "Emma");
        await ForgotPasswordPage.OpenAsync();

        await ForgotPasswordPage.SubmitAsync(user.Email);

        await Expect(ForgotPasswordPage.Heading).ToHaveTextAsync("Check your inbox");
        await Expect(Page.GetByText("not verified")).ToBeHiddenAsync();
        // Asked after the refused one, and still emailed.
        await AskForLinkAsync(await CreateUserAsync("Lotte"));
        Environment.App.Logs.Messages.Should().Contain(m =>
            m.StartsWith("A link to choose a new password could not be emailed: Resend could not send the email: The example.com domain is not verified."));
    }

    /// <summary>Asks for a link to choose a new password, and returns the one that is emailed.</summary>
    private async Task<string> AskForLinkAsync(TestUser user)
    {
        await ForgotPasswordPage.OpenAsync();
        await ForgotPasswordPage.SubmitAsync(user.Email);
        return (await Environment.Resend.WaitForEmailToAsync(user.Email)).LinkPath;
    }
}
