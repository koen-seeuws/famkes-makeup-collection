using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class SignedOutTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private SignInPage SignInPage => new(Page);

    [Theory]
    [InlineData("/")]
    [InlineData("/products")]
    [InlineData("/tools")]
    [InlineData("/wishlist")]
    [InlineData("/sharing")]
    [InlineData("/profile")]
    [InlineData("/admin")]
    public async Task Page_WithoutSigningIn_AsksToSignIn(string path)
    {
        await Page.GotoAsync(path);

        await SignInPage.ExpectAskedForAsync(path);
    }

    [Fact]
    public async Task SignOut_AsksToSignInAgain()
    {
        await SignInAsync();
        await App.OpenAsync("/");
        await Expect(Page.GetByText("Your collection is still empty")).ToBeVisibleAsync();

        await new MenuElement(Page).SignOutButton.ClickAsync();
        await Expect(SignInPage.Heading).ToBeVisibleAsync();

        await Page.GotoAsync("/products");
        await SignInPage.ExpectAskedForAsync("/products");
    }

    [Fact]
    public async Task SessionThatEnded_WhileTheAppIsOpen_AsksToSignInAndContinues()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"));
        await App.OpenAsync("/products");
        // Shown once everything is loaded; until then the page itself would notice that the session ended.
        await Expect(Page.GetByText("No products here yet")).ToBeVisibleAsync();

        await Context.ClearCookiesAsync();
        await new MenuElement(Page).Link("Tools").ClickAsync();
        await SignInPage.ExpectAskedForAsync("/tools");
        await SignInPage.SubmitAsync(user.Email, TestUser.Password);

        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush"]);
    }
}
