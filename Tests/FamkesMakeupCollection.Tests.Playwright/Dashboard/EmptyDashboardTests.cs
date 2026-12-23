using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Dashboard;

public sealed class EmptyDashboardTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private DashboardPage Dashboard => new(Page);

    private ILocator EmptyCollection => App.EmptyState.Root.GetByText("Your collection is still empty");

    [Fact]
    public async Task EmptyCollection_AddingTheFirstProduct_ShowsTheFigures()
    {
        await SignInAsync();
        await App.OpenAsync("/");
        await Expect(EmptyCollection).ToBeVisibleAsync();
        await Expect(App.EmptyState.Root.GetByText("Start with whatever is in your makeup bag today.")).ToBeVisibleAsync();

        await App.Button("Add your first product").ClickAsync();
        var dialog = App.Dialog("Add product");
        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.SaveAsync();

        await Expect(Dashboard.Stat("Products").Value).ToHaveTextAsync("1");
        await Expect(EmptyCollection).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(CollectionStatus.Owned)]
    [InlineData(CollectionStatus.Wishlist)]
    public async Task Collection_WithOnlyATool_IsNotEmpty(CollectionStatus status)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush") with { Status = status });

        await App.OpenAsync("/");

        await Expect(Dashboard.Stat("Tools").Root).ToBeVisibleAsync();
        await Expect(EmptyCollection).ToBeHiddenAsync();
    }

    [Fact]
    public async Task EmptyCollection_OfSomebodyWhoCanOpenAnotherCollection_StaysEmpty()
    {
        var other = await CreateUserAsync("Sofie");
        await other.AddAsync(Items.Product("Velvet Lipstick"));
        var user = await SignInAsync();
        await other.ShareWithAsync(user, CollectionRole.Editor);

        await App.OpenAsync("/");

        await Expect(EmptyCollection).ToBeVisibleAsync();
    }
}
