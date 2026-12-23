using System.Text.RegularExpressions;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

public sealed class OpenCollectionTests(TestEnvironment environment) : SharingTest(environment)
{
    [Fact]
    public async Task Picker_ShowsTheSamePageOfAnotherCollection()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await member.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/products");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Silk Blush"]);

        await SharedCollection.PickAsync(owner.Name);
        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick"]);

        await SharedCollection.PickAsync(SharedCollectionElement.OwnCollection);
        await Expect(App.ItemTitles).ToHaveTextAsync(["Silk Blush"]);
        await Expect(SharedCollection.Banner).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Picker_OnAPageWithoutACollection_GoesToTheDashboard()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await App.OpenAsync("/sharing");

        await SharedCollection.PickAsync(owner.Name);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(SharedCollection.Banner).ToContainTextAsync(owner.Name);
    }

    [Fact]
    public async Task SharedWithMe_LinksToTheDashboardOfTheCollection()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await App.OpenAsync("/sharing");

        await SharingPage.OpenCollectionAsync(owner.Name);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(SharedCollection.Banner).ToContainTextAsync(owner.Name);
        await Expect(SharedCollection.Picker).ToHaveValueAsync(owner.Name);
    }

    [Fact]
    public async Task Menu_KeepsTheCollectionOpen()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        var key = await owner.GetCollectionKeyAsync();
        await OpenCollectionOfAsync(owner, "/");

        foreach (var menuItem in new[] { "Products", "Tools", "Wishlist", "Dashboard" })
        {
            await App.Menu.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = menuItem, Exact = true }).ClickAsync();

            await Expect(App.Heading).ToHaveTextAsync(menuItem);
            await Expect(Page).ToHaveURLAsync(new Regex($@"\?collection={key}$"));
            await Expect(SharedCollection.Banner).ToContainTextAsync(owner.Name);
        }
    }

    [Fact]
    public async Task CollectionThatIsNotShared_ShowsAWarningWithAWayBack()
    {
        var stranger = await CreateUserAsync("Julie");
        await stranger.AddAsync(Items.Product("Velvet Lipstick"));
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"));

        await ExpectNoAccessToAsync(stranger);
        await Expect(SharedCollection.Picker).ToHaveCountAsync(0);
        await SharedCollection.OpenOwnCollectionLink.ClickAsync();

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Expect(new DashboardPage(Page).Stat("Tools").Value).ToHaveTextAsync("1");
        await Expect(SharedCollection.NotSharedWarning).ToBeHiddenAsync();
    }

    [Fact]
    public async Task CollectionThatIsNoLongerShared_ShowsAWarningAfterARefresh()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await OpenCollectionOfAsync(owner, "/products");
        await Expect(App.Item("Velvet Lipstick").Root).ToBeVisibleAsync();

        await owner.StopSharingWithAsync(member);
        await Page.ReloadAsync();

        await Expect(SharedCollection.NotSharedWarning).ToBeVisibleAsync();
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task CollectionThatIsNoLongerShared_ShowsAWarningOnTheNextPage()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await OpenCollectionOfAsync(owner, "/products");
        await Expect(SharedCollection.Banner).ToBeVisibleAsync();

        await owner.StopSharingWithAsync(member);
        await App.Menu.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Tools", Exact = true }).ClickAsync();

        await Expect(SharedCollection.NotSharedWarning).ToBeVisibleAsync();
        await Expect(App.EmptyState.Root).ToBeHiddenAsync();
    }

    [Fact]
    public async Task EditorWhoMayOnlyLookFromNowOn_CanNotDeleteWithAPageThatWasStillOpen()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await OpenCollectionOfAsync(owner, "/products");
        await Expect(App.Item("Velvet Lipstick").DeleteButton).ToBeVisibleAsync();

        await owner.ChangeRoleOfAsync(member, CollectionRole.Viewer);
        await App.Item("Velvet Lipstick").DeleteButton.ClickAsync();
        await App.Dialog("Delete").ConfirmAsync("Delete");

        await App.ExpectMessageAsync("You can look at this collection, but not change it.");
        (await owner.GetProductsAsync()).Should().ContainSingle(product => product.Name == "Velvet Lipstick");
    }
}
