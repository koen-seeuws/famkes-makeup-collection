using System.Text.RegularExpressions;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

/// <summary>What the user sees while something is being loaded, and when that doesn't work.</summary>
public sealed class LoadingTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Start_ShowsThatTheAppIsBeingOpened_UntilItRuns()
    {
        await SignInAsync();
        var started = new TaskCompletionSource();
        await Page.RouteAsync(new Regex(@"\.wasm"), async route =>
        {
            await started.Task;
            await route.ContinueAsync();
        });
        var message = Page.GetByText("Opening your collection...");

        await Page.GotoAsync("/products", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Expect(message).ToBeVisibleAsync();
        started.SetResult();

        await Expect(App.Heading).ToHaveTextAsync("Products");
        await Expect(message).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData("/", "The dashboard could not be loaded")]
    [InlineData("/products", "The products could not be loaded")]
    [InlineData("/tools", "The tools could not be loaded")]
    [InlineData("/wishlist", "The wishlist could not be loaded")]
    public async Task Page_ThatCanNotBeLoaded_CanBeTriedAgain(string path, string title)
    {
        var api = new Regex("/api/(products|tools|collection/summary)");
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = Presentation.Contracts.CollectionStatus.Wishlist });
        await user.AddAsync(Items.Tool("Fan Brush"));
        await Page.RouteAsync(api, route => route.AbortAsync());

        await App.OpenAsync(path);
        await Expect(App.EmptyState.Root.GetByText(title)).ToBeVisibleAsync();
        await Page.UnrouteAsync(api);
        await App.EmptyState.Button("Try again").ClickAsync();

        await Expect(App.EmptyState.Root).ToBeHiddenAsync();
        await Expect(Page.Locator(".item-card, .stat-card").First).ToBeVisibleAsync();
    }
}
