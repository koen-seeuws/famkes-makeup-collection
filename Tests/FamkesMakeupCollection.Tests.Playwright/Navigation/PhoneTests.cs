using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Navigation;

public sealed class PhoneTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private MenuElement Menu => new(Page);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Page.SetViewportSizeAsync(390, 844);
    }

    [Fact]
    public async Task Menu_IsHiddenUntilItIsOpened()
    {
        await OpenWithHiddenMenuAsync();

        await Menu.ToggleAsync();

        await Expect(Menu.Link("Tools")).ToBeInViewportAsync();
    }

    [Fact]
    public async Task Menu_ClosesAfterChoosingAPage()
    {
        await OpenWithHiddenMenuAsync();

        await Menu.ToggleAsync();
        await Expect(Menu.Link("Tools")).ToBeInViewportAsync();
        await Menu.Link("Tools").ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync("Tools");
        await Expect(Menu.Link("Tools")).Not.ToBeInViewportAsync();
    }

    [Fact]
    public async Task Menu_ClosesAfterChoosingAnotherCollection()
    {
        var owner = await CreateUserAsync("Sofie");
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        var user = await SignInAsync();
        await owner.ShareWithAsync(user, CollectionRole.Viewer);
        await App.OpenAsync("/products");
        await Expect(Menu.Link("Tools")).Not.ToBeInViewportAsync();

        await Menu.ToggleAsync();
        await Expect(Menu.Link("Tools")).ToBeInViewportAsync();
        await new SharedCollectionElement(Page).PickAsync(owner.Name);

        await Expect(App.Item("Velvet Lipstick").Root).ToBeVisibleAsync();
        await Expect(Menu.Link("Tools")).Not.ToBeInViewportAsync();
    }

    [Fact]
    public async Task Filters_AreBehindAButtonThatTellsHowManyAreOn()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await user.AddAsync(Items.Product("Silk Blush", category: ProductCategory.Cheeks));
        await App.OpenAsync("/products");
        await Expect(App.Toolbar.Field("Category")).ToBeHiddenAsync();

        await App.Toolbar.Button("Filters").ClickAsync();
        await App.Toolbar.ChooseAsync("Category", "Lips");

        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick"]);
        await App.Toolbar.Button("Filters (1)").ClickAsync();
        await Expect(App.Toolbar.Field("Category")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task UserName_IsLeftOut_ButSigningOutIsPossible()
    {
        await SignInAsync();
        await App.OpenAsync("/products");

        await Expect(Menu.SignOutButton).ToBeInViewportAsync();
        await Expect(Menu.UserName).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Page_FitsTheWidthOfTheScreen()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Long-lasting Extra Volume Velvet Matte Lipstick", "Bloomly Professional") with { Shade = "04 Rosewood at Dusk" });

        await App.OpenAsync("/products");

        await Expect(App.Item("Long-lasting Extra Volume Velvet Matte Lipstick").Root).ToBeInViewportAsync(new() { Ratio = 0.5f });
        (await Page.EvaluateAsync<int>("document.documentElement.scrollWidth")).Should().BeLessThanOrEqualTo(390);
    }

    /// <summary>
    /// An iPhone tells that it takes over the touch, but not to the tooltip that the finger is no longer on it. The finger can
    /// be next to the button already by then, here on the title. Other browsers do tell, so the events of an iPhone are imitated.
    /// </summary>
    [Fact]
    public async Task Tooltip_Closes_WhenAFingerOnItStartsToScroll()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { Notes = "A gift from Sofie." });
        await App.OpenAsync("/products");
        var icon = App.Item("Velvet Lipstick").NotesIcon;
        var tooltip = Page.GetByText("A gift from Sofie.");
        await icon.Locator("xpath=..").DispatchEventAsync("pointerenter", new { pointerType = "touch" });
        await Expect(tooltip).ToBeVisibleAsync();

        await App.ItemTitles.DispatchEventAsync("pointercancel", new { pointerType = "touch", bubbles = true });

        await Expect(tooltip).ToBeHiddenAsync();
    }

    /// <summary>The menu closes by itself once the app knows how narrow the screen is.</summary>
    private async Task OpenWithHiddenMenuAsync()
    {
        await SignInAsync();
        await App.OpenAsync("/products");
        await Expect(Menu.Link("Tools")).Not.ToBeInViewportAsync();
    }
}
