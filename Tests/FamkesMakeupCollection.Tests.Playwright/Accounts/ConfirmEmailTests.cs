using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

/// <summary>Signing up with an invite that wasn't emailed: then people first have to confirm their email address.</summary>
public sealed class ConfirmEmailTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private const string ConfirmFirst = "Did you just sign up? Then first confirm your email address, with the link we emailed you.";

    private RegisterPage RegisterPage => new(Page);
    private ConfirmEmailPage ConfirmEmailPage => new(Page);
    private SignInPage SignInPage => new(Page);

    [Fact]
    public async Task SigningIn_IsPossibleOnceTheEmailAddressIsConfirmed()
    {
        var account = new NewAccount();
        await SignUpAsync(account);
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Check your inbox");
        await Expect(RegisterPage.Confirmation).ToContainTextAsync($"We emailed a link to {account.Email}.");

        await SignInPage.OpenAsync();
        await Expect(Page.GetByText(ConfirmFirst)).ToBeHiddenAsync();
        await SignInPage.SubmitAsync(account.Email, account.Password);
        await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
        await Expect(Page.GetByText(ConfirmFirst)).ToBeVisibleAsync();

        var email = await Environment.Resend.WaitForEmailToAsync(account.Email);
        email.Subject.Should().Be("Confirm your email address for Famke's Makeup Collection");
        await ConfirmEmailPage.OpenAsync(email.LinkPath);
        await Expect(Page).ToHaveTitleAsync("Confirm your email address · Famke's Makeup Collection");
        await Expect(Page.GetByText($"You signed up with {account.Email}.")).ToBeVisibleAsync();
        await ConfirmEmailPage.SubmitAsync();

        await Expect(SignInPage.Notice).ToHaveTextAsync("Your email address is confirmed. You can sign in now.");
        await SignInPage.SubmitAsync(account.Email, account.Password);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(new MenuElement(Page).UserName).ToHaveTextAsync(account.Name);
    }

    [Fact]
    public async Task MistypedEmail_IsCorrectedBySigningUpAgain()
    {
        var account = new NewAccount();
        var mistyped = account with { Email = $"mistyped.{account.Email}" };
        await SignUpAsync(mistyped);
        await RegisterPage.SignUpAgainLink.ClickAsync();
        await Expect(RegisterPage.Confirmation).ToContainTextAsync($"we emailed a link to {mistyped.Email} to confirm that address");
        await Expect(RegisterPage.Form.Field("First name")).ToHaveValueAsync(account.FirstName);
        await Expect(RegisterPage.Form.Field("Last name")).ToHaveValueAsync(account.LastName);
        await Expect(RegisterPage.Form.Field("Email (you sign in with it)")).ToHaveValueAsync(mistyped.Email);

        await RegisterPage.SubmitAsync(account);
        await Expect(RegisterPage.Confirmation).ToContainTextAsync($"We emailed a link to {account.Email}.");

        await ConfirmEmailPage.OpenAsync((await Environment.Resend.WaitForEmailToAsync(mistyped.Email)).LinkPath);
        await ConfirmEmailPage.ExpectLinkNotValidAsync();
        await ConfirmEmailPage.ConfirmAsync((await Environment.Resend.WaitForEmailToAsync(account.Email)).LinkPath);
        await SignInPage.SubmitAsync(account.Email, account.Password);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    [Fact]
    public async Task SigningUpTwice_WithTheSameEmail_AsksToLookInTheInbox()
    {
        var account = new NewAccount();
        var invite = await SignUpAsync(account);
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Check your inbox");

        await RegisterPage.OpenAsync(invite);
        await RegisterPage.SubmitAsync(account);

        await Expect(RegisterPage.Error).ToHaveTextAsync(
            $"We just emailed a link to {account.Email}. Look in that inbox, or try again in a minute.");
        Environment.Resend.EmailsTo(account.Email).Should().ContainSingle();
    }

    [Fact]
    public async Task ChangingTheEmailOfAnInvite_MeansConfirmingIt()
    {
        var account = new NewAccount();
        await RegisterPage.OpenAsync(await Environment.App.CreateInviteAsync(emailedTo: $"work.{account.Email}"));

        await RegisterPage.SubmitAsync(account);

        await Expect(RegisterPage.Heading).ToHaveTextAsync("Check your inbox");
    }

    [Fact]
    public async Task EmailThatCannotBeSent_SaysSoAndCanBeTriedAgain()
    {
        var account = new NewAccount();
        var refused = account with { Email = $"{FakeResendServer.RefusedRecipient}{account.Email}" };
        await SignUpAsync(refused);
        await Expect(RegisterPage.Error).ToHaveTextAsync(
            $"We could not send an email to {refused.Email}, to confirm that it's yours. Check the address, or try again later.");

        await RegisterPage.SubmitAsync(account);

        await Expect(RegisterPage.Heading).ToHaveTextAsync("Check your inbox");
    }

    [Fact]
    public async Task Link_ThatWasUsed_IsNotValidAndLeadsToSigningIn()
    {
        var account = new NewAccount();
        await SignUpAsync(account);
        var link = (await Environment.Resend.WaitForEmailToAsync(account.Email)).LinkPath;
        await ConfirmEmailPage.ConfirmAsync(link);

        await ConfirmEmailPage.OpenAsync(link);
        await ConfirmEmailPage.ExpectLinkNotValidAsync();
        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Go to sign in" }).ClickAsync();

        await Expect(SignInPage.Heading).ToBeVisibleAsync();
    }

    /// <summary>E.g. with the page open in two tabs.</summary>
    [Fact]
    public async Task Link_UsedWhileThePageIsOpen_IsRefusedWithAnError()
    {
        var account = new NewAccount();
        await SignUpAsync(account);
        var link = (await Environment.Resend.WaitForEmailToAsync(account.Email)).LinkPath;
        var otherTab = await Context.NewPageAsync();
        await otherTab.GotoAsync(link);
        await ConfirmEmailPage.ConfirmAsync(link);

        var otherPage = new ConfirmEmailPage(otherTab);
        await otherPage.SubmitAsync();

        await Expect(otherPage.Error).ToHaveTextAsync("This link is invalid, has expired or has already been used.");
    }

    [Fact]
    public async Task ConfirmingWhileSomebodyElseIsSignedIn_SignsThemOut()
    {
        var account = new NewAccount();
        await SignInAsync();
        await SignUpAsync(account);

        await ConfirmEmailPage.ConfirmAsync((await Environment.Resend.WaitForEmailToAsync(account.Email)).LinkPath);

        await Page.GotoAsync("/products");
        await SignInPage.ExpectAskedForAsync("/products");
    }

    /// <summary>Signs up with a new invite, and returns the link of that invite.</summary>
    private async Task<string> SignUpAsync(NewAccount account)
    {
        var invite = await Environment.App.CreateInviteAsync();
        await RegisterPage.OpenAsync(invite);
        await RegisterPage.SubmitAsync(account);
        return invite;
    }
}
