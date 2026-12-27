using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

public sealed class MenuTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private MenuElement Menu => new(Page);

    [Theory]
    [InlineData("Dashboard", "/", "Famke's Makeup Collection")]
    [InlineData("Products", "/products", "Products · Famke's Makeup Collection")]
    [InlineData("Tools", "/tools", "Tools · Famke's Makeup Collection")]
    [InlineData("Wishlist", "/wishlist", "Wishlist · Famke's Makeup Collection")]
    [InlineData("Colour families", "/colour-families", "Colour families · Famke's Makeup Collection")]
    [InlineData("Labels", "/labels", "Labels · Famke's Makeup Collection")]
    [InlineData("Finishes", "/finishes", "Finishes · Famke's Makeup Collection")]
    [InlineData("Sharing", "/sharing", "Sharing · Famke's Makeup Collection")]
    [InlineData("Profile", "/profile", "Profile · Famke's Makeup Collection")]
    [InlineData("Admin", "/admin", "Admin · Famke's Makeup Collection")]
    public async Task Menu_OpensThePageAndMarksIt(string name, string path, string title)
    {
        await SignInAsync(isAdmin: true);
        // A page that is not in the menu, so nothing is marked yet.
        await App.OpenAsync("/not-found");
        await Expect(Menu.Link(name)).ToBeVisibleAsync();
        await Expect(Menu.ActiveLinks).ToHaveCountAsync(0);

        await Menu.Link(name).ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync(name);
        await Expect(Page).ToHaveURLAsync(path);
        await Expect(Page).ToHaveTitleAsync(title);
        await Expect(Menu.ActiveLinks).ToHaveTextAsync([name]);
    }

    [Fact]
    public async Task BackButton_GoesToThePreviousPage()
    {
        await SignInAsync();
        await App.OpenAsync("/products");
        await Menu.Link("Tools").ClickAsync();
        await Expect(App.Heading).ToHaveTextAsync("Tools");

        await Page.GoBackAsync();

        await Expect(App.Heading).ToHaveTextAsync("Products");
        await Expect(Menu.ActiveLinks).ToHaveTextAsync(["Products"]);
    }

    [Fact]
    public async Task ToggleNavigation_HidesTheMenuAndShowsItAgain()
    {
        await SignInAsync();
        await App.OpenAsync("/products");
        await Expect(Menu.Link("Products")).ToBeInViewportAsync();

        await Menu.ToggleAsync();
        await Expect(Menu.Link("Products")).Not.ToBeInViewportAsync();

        await Menu.ToggleAsync();
        await Expect(Menu.Link("Products")).ToBeInViewportAsync();
    }
}
