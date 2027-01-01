using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

public sealed class PinFiltersTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Filters_ScrollAlongWithThePage()
    {
        await OpenProductsAsync();
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "false");

        await ScrollToAsync(900);

        await Expect(App.Toolbar.Root).Not.ToBeInViewportAsync();
    }

    [Theory]
    [InlineData(1400, 1000)]
    [InlineData(820, 1100)]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    [InlineData(568, 320)]
    public async Task PinnedFilters_StayBelowTheAppBar_WithSomeSpace(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await OpenProductsAsync();

        await App.PinButton.ClickAsync();
        await ScrollToAsync(900);

        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(App.Toolbar.Root).ToBeInViewportAsync(new() { Ratio = 1 });
        var appBar = await BoxAsync(Page.Locator(".mud-appbar"));
        var toolbar = await BoxAsync(App.Toolbar.Root);
        var space = toolbar.Y - appBar.Y - appBar.Height;
        space.Should().BeInRange(16, 24);

        // The cards don't show in between.
        var inBetween = await Page.EvaluateAsync<string>("([x, y]) => document.elementFromPoint(x, y).className",
            new[] { toolbar.X + 40, toolbar.Y - space / 2 });
        inBetween.Should().Be("item-toolbar-gap");

        // Can only be clicked when the cards pass behind it.
        await App.PinButton.ClickAsync();
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "false");
        await Expect(App.Toolbar.Root).Not.ToBeInViewportAsync();
    }

    [Fact]
    public async Task Pin_IsRememberedForAllPages()
    {
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();

        await Page.ReloadAsync();
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "true");

        await Page.GoWithinAppAsync("/tools");
        await Expect(App.Heading).ToHaveTextAsync("Tools");
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "true");

        await App.PinButton.ClickAsync();
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "false");

        await App.OpenAsync("/products");
        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Fact]
    public async Task Pin_StillWorks_WhenTheBrowserKeepsNothing()
    {
        await Page.AddInitScriptAsync("Object.defineProperty(window, 'localStorage', { get() { throw new DOMException('Not allowed', 'SecurityError'); } });");
        await OpenProductsAsync();

        await App.PinButton.ClickAsync();
        await ScrollToAsync(900);

        await Expect(App.PinButton).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(App.Toolbar.Root).ToBeInViewportAsync(new() { Ratio = 1 });
    }

    [Fact]
    public async Task ListOfAFilter_StaysBelowIt_WhilePinned()
    {
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await ScrollToAsync(900);

        await App.Toolbar.Field("Category").ClickAsync();
        await ExpectListBelowAsync("Category");

        await ScrollToAsync(1200);
        await ExpectListBelowAsync("Category");

        await App.Toolbar.ListOption("Cheeks").ClickAsync();
        await Expect(Page.GetByText("No products match your filters")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(1400, 1000)]
    [InlineData(744, 1133)]
    [InlineData(620, 900)]
    public async Task Card_ThatGetsTheFocus_IsNotBehindPinnedFilters(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        var button = App.Item("Product 07").OpenButton;

        // Right behind the filters, where the browser takes it to be in sight.
        await ScrollToAsync((int)(await BoxAsync(button)).Y - 120);
        await button.FocusAsync();

        var toolbar = await BoxAsync(App.Toolbar.Root);
        (await BoxAsync(button)).Y.Should().BeGreaterThan(toolbar.Y + toolbar.Height);
    }

    [Fact]
    public async Task ClearFilters_ThatGetsTheFocus_IsNotBehindPinnedFilters()
    {
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await App.SearchField.FillAsync("Product");
        var button = App.Button("Clear filters");

        await ScrollToAsync((int)(await BoxAsync(button)).Y - 120);
        await button.FocusAsync();

        var toolbar = await BoxAsync(App.Toolbar.Root);
        (await BoxAsync(button)).Y.Should().BeGreaterThan(toolbar.Y + toolbar.Height);
    }

    [Fact]
    public async Task OtherCards_StartRightBelowPinnedFilters_AlsoFromFarDownThePage()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();

        await ScrollToAsync(3000);
        await App.SearchField.FillAsync("Product 1");
        await ExpectRightBelowFiltersAsync("Product 10");

        await ScrollToAsync(1000);
        await App.SearchField.FillAsync("Product");
        await ExpectRightBelowFiltersAsync("Product 01");

        await ScrollToAsync(3000);
        await App.Toolbar.Button("Filters").ClickAsync();
        await App.SortByAsync("Brand");
        await App.Toolbar.Button("Filters").ClickAsync();
        await ExpectRightBelowFiltersAsync("Product 01");
    }

    [Fact]
    public async Task OnAPhone_PinnedFilters_AreAllBehindTheButton_AlsoTheStatus()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenProductsAsync();
        await Expect(App.Toolbar.Option("Owned")).ToBeVisibleAsync();

        await App.PinButton.ClickAsync();
        await Expect(App.SearchField).ToBeVisibleAsync();
        await Expect(App.Toolbar.Option("Owned")).ToBeHiddenAsync();
        await Expect(App.Toolbar.Button("Add product")).ToBeVisibleAsync();
        await Expect(App.Toolbar.Button("Filters")).ToHaveTextAsync("");
        await Expect(App.FilterCount).ToHaveCountAsync(0);
        (await BoxAsync(App.Toolbar.Button("Filters"))).Width.Should().BeLessThan(48);
        (await BoxAsync(App.Toolbar.Root)).Height.Should().BeLessThan(80);

        await App.Toolbar.Button("Filters").ClickAsync();
        await App.Toolbar.Option("Owned").ClickAsync();
        await App.Toolbar.ChooseAsync("Category", "Lips");

        await Expect(App.FilterCount).ToHaveTextAsync("2");
        await App.Toolbar.Button("Filters (2)").ClickAsync();
        await Expect(App.Toolbar.Option("Owned")).ToBeHiddenAsync();
        await Expect(App.Toolbar.Field("Category")).ToBeHiddenAsync();

        // The status can be seen again, so it no longer counts.
        await App.PinButton.ClickAsync();
        await Expect(App.Toolbar.Option("Owned")).ToBeVisibleAsync();
        await App.Toolbar.Button("Filters (1)").ClickAsync();
        await Expect(App.Toolbar.Field("Category")).ToBeVisibleAsync();

        // Pinned again, they don't cover the cards at once.
        await App.PinButton.ClickAsync();
        await Expect(App.Toolbar.Field("Category")).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(390, 500, 900)]
    [InlineData(844, 390, 900)]
    [InlineData(568, 320, 900)]
    [InlineData(390, 500, 0)]
    [InlineData(844, 390, 0)]
    [InlineData(568, 320, 0)]
    public async Task OnASmallScreen_OpenFilters_FitAndCanAllBeReached(int width, int height, int scrollTo)
    {
        await Page.SetViewportSizeAsync(width, height);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await ScrollToAsync(scrollTo);

        await App.Toolbar.Button("Filters").ClickAsync();

        await Expect(App.Toolbar.Root).ToBeInViewportAsync(new() { Ratio = 1 });
        await App.GroupByCategorySwitch().ClickAsync();
        await Expect(App.GroupByCategorySwitch()).ToBeCheckedAsync();
    }

    [Theory]
    [InlineData(320, 640)]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    [InlineData(568, 320)]
    public async Task OnASmallScreen_AnItemCanBeAdded_FromPinnedFilters(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await App.Toolbar.Button("Filters").ClickAsync();
        await App.Toolbar.Option("Owned").ClickAsync();
        await App.Toolbar.Button("Filters (1)").ClickAsync();
        await ScrollToAsync(900);

        // All on one row, also with a filter on.
        await Expect(App.Toolbar.Button("Add product")).ToBeInViewportAsync(new() { Ratio = 1 });
        (await BoxAsync(App.Toolbar.Root)).Height.Should().BeLessThan(80);

        await App.Toolbar.Button("Add product").ClickAsync();
        await Expect(App.Dialog("Add product").Root).ToBeVisibleAsync();
    }

    /// <summary>They would cover the item once it is closed again.</summary>
    [Fact]
    public async Task OnAPhone_PinnedFilters_CloseWhenAnItemIsOpened()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await ScrollToAsync(900);
        await App.Toolbar.Button("Filters").ClickAsync();
        await Expect(App.Toolbar.Field("Category")).ToBeVisibleAsync();

        await App.OpenDetailsAsync("Product 12");

        await Expect(App.Toolbar.Field("Category")).ToBeHiddenAsync();
        await Expect(App.SearchField).ToBeVisibleAsync();
    }

    [Fact]
    public async Task OnAPhone_TheKeyboard_GoesFromTheButtonToWhatItOpens()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await App.Toolbar.Button("Filters").ClickAsync();

        await Page.Keyboard.PressAsync("Tab");
        await Expect(App.PinButton).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Tab");
        await Expect(App.Toolbar.Option("All")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task OnAPhone_TheMenu_OpensOverPinnedFilters()
    {
        var menu = new MenuElement(Page);
        await Page.SetViewportSizeAsync(390, 844);
        await OpenProductsAsync();
        await App.PinButton.ClickAsync();
        await ScrollToAsync(900);

        await menu.ToggleAsync();
        await menu.Link("Dashboard").ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
    }

    /// <summary>Opens the page of somebody with enough products to scroll through.</summary>
    private async Task OpenProductsAsync()
    {
        var user = await SignInAsync();
        for (var number = 1; number <= 24; number++)
            await user.AddAsync(Items.Product($"Product {number:00}"));

        await App.OpenAsync("/products");
        await Expect(App.ItemTitles).ToHaveCountAsync(24);
    }

    private Task ScrollToAsync(int top) => Page.EvaluateAsync("top => window.scrollTo(0, top)", top);

    private async Task ExpectListBelowAsync(string filter)
    {
        await Expect(App.Toolbar.ListOptions.First).ToBeInViewportAsync(new() { Ratio = 1 });
        var field = await BoxAsync(App.Toolbar.Field(filter));
        var option = await BoxAsync(App.Toolbar.ListOptions.First);
        option.Y.Should().BeInRange(field.Y + field.Height - 1, field.Y + field.Height + 30);
        option.X.Should().BeInRange(field.X - 30, field.X + 30);
    }

    private async Task ExpectRightBelowFiltersAsync(string item)
    {
        await Expect(App.Item(item).Root).ToBeInViewportAsync(new() { Ratio = 1 });
        var toolbar = await BoxAsync(App.Toolbar.Root);
        (await BoxAsync(App.Item(item).Root)).Y.Should().BeInRange(toolbar.Y + toolbar.Height, toolbar.Y + toolbar.Height + 70);
    }

    private static async Task<LocatorBoundingBoxResult> BoxAsync(ILocator element) =>
        await element.BoundingBoxAsync() ?? throw new InvalidOperationException("It is not on the page.");
}
