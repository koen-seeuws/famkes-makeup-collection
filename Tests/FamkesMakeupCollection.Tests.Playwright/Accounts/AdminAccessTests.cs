using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

public sealed class AdminAccessTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private MenuElement Menu => new(Page);

    [Fact]
    public async Task Administrator_SeesAllUsersAndTheirRoles()
    {
        var user = await CreateUserAsync("Lotte");
        var admin = await SignInAsync(isAdmin: true);
        await App.OpenAsync("/");

        await Menu.Link("Admin").ClickAsync();

        var adminPage = new AdminPage(Page);
        await Expect(adminPage.User(user.Email).GetByRole(AriaRole.Cell).First).ToHaveTextAsync(user.Name);
        await Expect(adminPage.User(user.Email).GetByRole(AriaRole.Cell).Nth(2)).ToHaveTextAsync("User");
        await Expect(adminPage.User(admin.Email).GetByRole(AriaRole.Cell).Nth(2)).ToHaveTextAsync("Administrator");
    }

    [Fact]
    public async Task OtherUser_DoesNotSeeTheAdminPageInTheMenu()
    {
        await SignInAsync();

        await App.OpenAsync("/");

        await Expect(Menu.Links).ToHaveTextAsync(["Dashboard", "Products", "Tools", "Wishlist", "Colour families", "Labels", "Finishes", "Sharing", "Profile"]);
    }

    [Fact]
    public async Task OtherUser_WhoOpensTheAdminPage_GetsTheDashboard()
    {
        await SignInAsync();

        await App.OpenAsync("/admin");

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    [Fact]
    public async Task OtherUser_WhoGoesToTheAdminPageWithinTheApp_HasNoAccess()
    {
        await SignInAsync();
        await App.OpenAsync("/");

        await Page.GoWithinAppAsync("/admin");

        await Expect(Page.GetByText("You don't have access to this page.")).ToBeVisibleAsync();
        await Expect(App.Button("Create invite link")).ToBeHiddenAsync();
    }
}
