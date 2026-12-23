using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class SignInTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private const string WrongPassword = "wrong horse battery";

    private SignInPage SignInPage => new(Page);

    [Fact]
    public async Task SignIn_WithTheRightPassword_OpensTheDashboard()
    {
        var user = await CreateUserAsync("Emma");
        await SignInPage.OpenAsync();
        await Expect(Page).ToHaveTitleAsync("Sign in · Famke's Makeup Collection");

        await SignInPage.SubmitAsync(user.Email, TestUser.Password);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(new MenuElement(Page).UserName).ToHaveTextAsync(user.Name);
    }

    [Fact]
    public async Task SignIn_WithAWrongPassword_IsRefused()
    {
        var user = await CreateUserAsync("Emma");
        await SignInPage.OpenAsync();

        await SignInPage.SubmitAsync(user.Email, WrongPassword);

        await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
    }

    /// <summary>The message is the same as for a wrong password, so nobody can find out who has an account.</summary>
    [Fact]
    public async Task SignIn_WithAnUnknownEmail_IsRefusedWithTheSameMessage()
    {
        await SignInPage.OpenAsync();

        await SignInPage.SubmitAsync("nobody@example.com", TestUser.Password);

        await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
    }

    [Fact]
    public async Task SignIn_WithoutEmailAndPassword_SaysWhatIsMissing()
    {
        await SignInPage.OpenAsync();

        await SignInPage.SubmitAsync("", "");

        await Expect(SignInPage.Form.Root.GetByText("Enter your email address.")).ToBeVisibleAsync();
        await Expect(SignInPage.Form.Root.GetByText("Enter your password.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SignIn_AfterFiveWrongPasswords_IsRefusedEvenWithTheRightOne()
    {
        var user = await CreateUserAsync("Emma");
        for (var attempt = 1; attempt <= 5; attempt++)
            await TryAsync(WrongPassword);

        await TryAsync(TestUser.Password);

        // Opens the page again every time: the message of the previous attempt has to be gone.
        async Task TryAsync(string password)
        {
            await SignInPage.OpenAsync();
            await SignInPage.SubmitAsync(user.Email, password);
            await Expect(SignInPage.Error).ToHaveTextAsync(SignInPage.Refused);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SignIn_IsOnlyRememberedAfterClosingTheBrowser_WhenAskedTo(bool keepSignedIn)
    {
        var user = await CreateUserAsync("Emma");
        await SignInPage.OpenAsync();

        await SignInPage.Form.Option("Keep me signed in").SetCheckedAsync(keepSignedIn);
        await SignInPage.SubmitAsync(user.Email, TestUser.Password);
        await Expect(App.Heading).ToHaveTextAsync("Dashboard");

        // A cookie without an expiry date is gone once the browser closes.
        const float untilTheBrowserCloses = -1;
        var cookie = (await Context.CookiesAsync()).Single(c => c.Name == user.LoginCookie.Name);
        (cookie.Expires != untilTheBrowserCloses).Should().Be(keepSignedIn);
    }

    [Fact]
    public async Task SignIn_WhenAPageAskedForIt_GoesBackToThatPage()
    {
        var user = await CreateUserAsync("Emma");
        await Page.GotoAsync("/tools");

        await SignInPage.SubmitAsync(user.Email, TestUser.Password);

        await Expect(App.Heading).ToHaveTextAsync("Tools");
        await Expect(Page).ToHaveURLAsync("/tools");
    }

    [Theory]
    [InlineData("https://evil.example.com/")]
    [InlineData("//evil.example.com/")]
    [InlineData(@"/\evil.example.com/")]
    public async Task SignIn_WithALinkToAnotherSite_StaysInTheApp(string returnUrl)
    {
        var user = await CreateUserAsync("Emma");
        await SignInPage.OpenAsync(returnUrl);

        await SignInPage.SubmitAsync(user.Email, TestUser.Password);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(Page).ToHaveURLAsync("/");
    }

    [Fact]
    public async Task SignInPage_WhenAlreadySignedIn_GoesStraightToTheApp()
    {
        await SignInAsync();

        await SignInPage.OpenAsync(returnUrl: "/wishlist");

        await Expect(App.Heading).ToHaveTextAsync("Wishlist");
    }
}
