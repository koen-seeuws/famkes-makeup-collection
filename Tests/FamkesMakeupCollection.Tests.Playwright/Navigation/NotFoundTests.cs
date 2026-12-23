using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

public sealed class NotFoundTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task UnknownAddress_WithinTheApp_ShowsTheNotFoundPage()
    {
        await SignInAsync();
        await App.OpenAsync("/products");

        await Page.GoWithinAppAsync("/nothing-here");

        await ExpectNotFoundAsync();
    }

    [Fact]
    public async Task UnknownAddress_OpenedInTheBrowser_ShowsTheNotFoundPage()
    {
        await SignInAsync();

        await App.OpenAsync("/nothing-here");

        await ExpectNotFoundAsync();
    }

    [Fact]
    public async Task GoToTheDashboard_LeadsBackToTheApp()
    {
        await SignInAsync();
        await App.OpenAsync("/not-found");

        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Go to the dashboard" }).ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(Page).ToHaveURLAsync("/");
    }

    private async Task ExpectNotFoundAsync()
    {
        await Expect(App.Heading).ToHaveTextAsync("Not found");
        await Expect(App.EmptyState.Root.GetByText("Nothing to see here")).ToBeVisibleAsync();
        await Expect(App.EmptyState.Root.GetByText("Sorry, the content you are looking for does not exist.")).ToBeVisibleAsync();
        await Expect(Page).ToHaveTitleAsync("Not found");
        await Page.ThemePicture("not-found").ExpectToBeLoadedAsync();
    }
}
