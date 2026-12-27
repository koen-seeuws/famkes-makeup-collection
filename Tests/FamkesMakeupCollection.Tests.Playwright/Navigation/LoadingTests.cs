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
    [InlineData("/colour-families", "The colour families could not be loaded")]
    [InlineData("/labels", "The labels could not be loaded")]
    [InlineData("/finishes", "The finishes could not be loaded")]
    public async Task Page_ThatCanNotBeLoaded_CanBeTriedAgain(string path, string title)
    {
        var api = new Regex("/api/(products|tools|colour-families|labels|finishes|collection/summary)");
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Status = Presentation.Contracts.CollectionStatus.Wishlist });
        await user.AddAsync(Items.Tool("Fan Brush"));
        await user.AddLabelsAsync("Vegan");
        await Page.RouteAsync(api, route => route.AbortAsync());

        await App.OpenAsync(path);
        await Expect(App.EmptyState.Root.GetByText(title)).ToBeVisibleAsync();
        await Page.UnrouteAsync(api);
        await App.EmptyState.Button("Try again").ClickAsync();

        await Expect(App.EmptyState.Root).ToBeHiddenAsync();
        await Expect(Page.Locator(".item-card, .stat-card, .choice-row").First).ToBeVisibleAsync();
    }

    /// <summary>Otherwise the form would say that there are no labels.</summary>
    [Fact]
    public async Task AddProduct_WaitsUntilTheLabelsAreLoaded()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan");
        var loaded = new TaskCompletionSource();
        await Page.RouteAsync(new Regex("/api/labels"), async route =>
        {
            await loaded.Task;
            await route.ContinueAsync();
        });

        await App.OpenAsync("/products");
        await Expect(App.Button("Add product")).ToBeDisabledAsync();
        loaded.SetResult();
        await App.Button("Add product").ClickAsync();

        await Expect(App.Dialog("Add product").Field("Labels")).ToBeEnabledAsync();
    }

    [Fact]
    public async Task AddProduct_WhenTheLabelsCanNotBeLoaded_SaysSo()
    {
        await SignInAsync();
        await Page.RouteAsync(new Regex("/api/labels"), route => route.AbortAsync());
        await App.OpenAsync("/products");
        await Expect(App.EmptyState.Root.GetByText("The products could not be loaded")).ToBeVisibleAsync();

        await App.Button("Add product").ClickAsync();

        await Expect(App.Dialog("Add product").Root.GetByText("The labels could not be loaded.")).ToBeVisibleAsync();
    }
}
