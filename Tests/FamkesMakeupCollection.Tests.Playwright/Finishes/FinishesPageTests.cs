using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Finishes;

public sealed class FinishesPageTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private FinishesPage Finishes => new(Page);

    [Fact]
    public async Task Finishes_AreThereFromTheStart()
    {
        await SignInAsync();

        await App.OpenAsync("/finishes");

        await Expect(Finishes.Names).ToHaveTextAsync(
        [
            "Cream", "Dewy", "Duochrome", "Glitter", "Glossy", "Holographic", "Matte", "Metallic", "Natural", "Pearl", "Radiant", "Satin",
            "Sheer", "Shimmer", "Soft matte", "Velvet"
        ]);
    }

    [Fact]
    public async Task Add_AFinishOfYourOwn_CanBeChosenForAProduct()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/finishes");

        await Finishes.AddForm.Field("Name").FillAsync("Blurred");
        await Finishes.AddForm.Button("Add finish").ClickAsync();
        await App.ExpectMessageAsync("'Blurred' added.");

        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");
        await form.ChooseAsync("Finish", "Blurred");
        await form.SaveAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Finish!.Name.Should().Be("Blurred");
    }

    [Fact]
    public async Task Rename_AlsoChangesTheProductsThatHaveIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { FinishKey = await user.GetFinishKeyAsync("Matte") });
        await App.OpenAsync("/finishes");

        await Finishes.Finishes.Button("Rename Matte").ClickAsync();
        var dialog = App.Dialog("Rename finish");
        await dialog.FillAsync("Name", "Flat");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Matte' is now called 'Flat'.");
        (await user.GetProductAsync("Velvet Lipstick")).Finish!.Name.Should().Be("Flat");
    }

    [Fact]
    public async Task Delete_TakesItOffTheProductsAndOffersItAgain()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { FinishKey = await user.GetFinishKeyAsync("Matte") });
        await App.OpenAsync("/finishes");

        await Finishes.Finishes.Button("Delete Matte").ClickAsync();
        var dialog = App.Dialog("Delete finish");
        await Expect(dialog.Root).ToContainTextAsync("It comes off 1 product; the products themselves stay.");
        await dialog.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Matte' deleted.");
        (await user.GetProductAsync("Velvet Lipstick")).Finish.Should().BeNull();
        await Expect(Finishes.Suggestion("Matte")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ProductCount_OpensTheProductsWithTheFinish()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { FinishKey = await user.GetFinishKeyAsync("Matte") });
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/finishes");

        await Finishes.Finishes.Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "1 product", Exact = true }).ClickAsync();

        await App.ExpectProductsAsync("Velvet Lipstick");
        await Expect(App.Toolbar.Field("Finish")).ToHaveValueAsync("Matte");
    }

    [Fact]
    public async Task FirstProduct_FromTheDashboard_CanHaveAFinish()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/");
        await App.Button("Add your first product").ClickAsync();
        var form = App.Dialog("Add product");
        await Expect(form.Root.GetByText("could not be loaded")).ToHaveCountAsync(0);

        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");
        await form.ChooseAsync("Finish", "Velvet");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Finish!.Name.Should().Be("Velvet");
    }
}
