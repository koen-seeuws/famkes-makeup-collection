using FamkesMakeupCollection.Presentation.Contracts.Invites;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class InviteTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    /// <summary>Finds this test's own invite among those of other tests.</summary>
    private readonly string _note = $"Lotte {Guid.NewGuid():N}";

    private AdminPage AdminPage => new(Page);
    private RegisterPage RegisterPage => new(Page);

    [Fact]
    public async Task CreateInvite_GivesALinkToCreateAnAccountWith()
    {
        await OpenAdminPageAsync();

        var link = await AdminPage.CreateInviteAsync(_note);
        await Expect(AdminPage.InviteStatus(_note)).ToHaveTextAsync("Open");

        await RegisterPage.OpenAsync(link);
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Create your account");
    }

    [Fact]
    public async Task EmailInvite_SendsTheLinkToCreateAnAccountWith()
    {
        var account = new NewAccount();
        await OpenAdminPageAsync();

        var link = await AdminPage.EmailInviteAsync(account.Email);

        await Expect(AdminPage.CreatedMessage).ToContainTextAsync($"The invite is on its way to {account.Email}.");
        await Expect(AdminPage.InviteStatus(account.Email)).ToHaveTextAsync("Open");
        var email = await Environment.Resend.WaitForEmailToAsync(account.Email);
        email.Subject.Should().Be("Your invite to Famke's Makeup Collection");
        new Uri(link).AbsolutePath.Should().Be(email.LinkPath);

        await RegisterPage.OpenAsync(email.LinkPath);
        await Expect(RegisterPage.Form.Field("Email (you sign in with it)")).ToHaveValueAsync(account.Email);
        await RegisterPage.SubmitAsync(account);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    [Fact]
    public async Task EmailInvite_ThatCannotBeSent_StillGivesTheLink()
    {
        var account = new NewAccount { Email = $"{FakeResendServer.RefusedRecipient}{Guid.NewGuid():N}@example.com" };
        await OpenAdminPageAsync();

        var link = await AdminPage.EmailInviteAsync(account.Email);

        await Expect(AdminPage.CreatedMessage).ToContainTextAsync(
            $"The invite could not be emailed to {account.Email}, so send the link yourself. Resend could not send the email: The example.com domain is not verified.");
        await RegisterPage.OpenAsync(link);
        await Expect(RegisterPage.Heading).ToHaveTextAsync("Create your account");
    }

    [Fact]
    public async Task EmailInvite_ToSomebodyWithAnAccount_IsRefused()
    {
        var other = await CreateUserAsync("Lotte");
        await OpenAdminPageAsync();

        await AdminPage.SubmitEmailInviteAsync(other.Email);

        await App.ExpectMessageAsync("Somebody already has an account with this email address.");
        await Expect(AdminPage.CreatedLink).ToBeHiddenAsync();
        Environment.Resend.EmailsTo(other.Email).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null, 7)]
    [InlineData("1 day", 1)]
    [InlineData("30 days", 30)]
    public async Task CreateInvite_IsValidForTheChosenTime(string? validFor, int expectedDays)
    {
        var admin = await OpenAdminPageAsync();

        await AdminPage.CreateInviteAsync(_note, validFor);

        var invite = await admin.GetInviteAsync(_note);
        (invite.ExpiresAt - invite.CreatedAt).Should().Be(TimeSpan.FromDays(expectedDays));
    }

    [Fact]
    public async Task CreatedLink_IsShownOnlyOnce()
    {
        await OpenAdminPageAsync();
        await AdminPage.CreateInviteAsync(_note);

        await AdminPage.OpenAsync();

        await Expect(AdminPage.Invite(_note)).ToBeVisibleAsync();
        await Expect(AdminPage.CreatedLink).ToBeHiddenAsync();
    }

    [Fact]
    public async Task CopyLink_PutsTheLinkOnTheClipboard()
    {
        await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenAdminPageAsync();
        var link = await AdminPage.CreateInviteAsync(_note);

        await App.Button("Copy link").ClickAsync();

        await App.ExpectMessageAsync("Invite link copied.");
        (await Page.EvaluateAsync<string>("navigator.clipboard.readText()")).Should().Be(link);
    }

    [Fact]
    public async Task Revoke_Confirmed_MakesTheLinkStopWorking()
    {
        var link = await Environment.App.CreateInviteAsync(_note);
        await OpenAdminPageAsync();

        var question = await AdminPage.AskToRevokeAsync(_note);
        await Expect(question.Root).ToContainTextAsync($"Revoke the invite for '{_note}'? Its link will stop working.");
        await question.ConfirmAsync("Revoke");

        await App.ExpectMessageAsync("Invite revoked.");
        await Expect(AdminPage.InviteStatus(_note)).ToHaveTextAsync("Revoked");
        await Expect(AdminPage.RevokeButton(_note)).ToBeHiddenAsync();
        await RegisterPage.OpenAsync(link);
        await RegisterPage.ExpectInviteNotValidAsync();
    }

    [Fact]
    public async Task Revoke_TheInviteThatWasJustCreated_TakesItsLinkAway()
    {
        await OpenAdminPageAsync();
        await AdminPage.CreateInviteAsync(_note);
        await Expect(AdminPage.CreatedLink).ToBeVisibleAsync();

        await (await AdminPage.AskToRevokeAsync(_note)).ConfirmAsync("Revoke");

        await Expect(AdminPage.InviteStatus(_note)).ToHaveTextAsync("Revoked");
        await Expect(AdminPage.CreatedLink).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Revoke_Cancelled_KeepsTheInvite()
    {
        await Environment.App.CreateInviteAsync(_note);
        var admin = await OpenAdminPageAsync();

        var question = await AdminPage.AskToRevokeAsync(_note);
        await question.ConfirmAsync("Cancel");

        await Expect(AdminPage.InviteStatus(_note)).ToHaveTextAsync("Open");
        (await admin.GetInviteAsync(_note)).Status.Should().Be(InviteStatus.Open);
    }

    [Fact]
    public async Task Invite_ThatWasUsed_SaysByWhom()
    {
        var account = new NewAccount();
        await RegisterPage.OpenAsync(await Environment.App.CreateInviteAsync(emailedTo: account.Email));
        await RegisterPage.SubmitAsync(account);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");

        await OpenAdminPageAsync();

        await Expect(AdminPage.InviteStatus(account.Email)).ToHaveTextAsync($"Used by {account.Email}");
        await Expect(AdminPage.RevokeButton(account.Email)).ToBeHiddenAsync();
        await Expect(AdminPage.User(account.Email)).ToContainTextAsync(account.Name);
    }

    /// <summary>Signs in as an administrator, and opens the page.</summary>
    private async Task<TestUser> OpenAdminPageAsync()
    {
        var admin = await SignInAsync(isAdmin: true);
        await AdminPage.OpenAsync();
        return admin;
    }
}
