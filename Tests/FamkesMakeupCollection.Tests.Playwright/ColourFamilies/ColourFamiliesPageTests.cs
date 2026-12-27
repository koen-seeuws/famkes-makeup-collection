using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.ColourFamilies;

public sealed class ColourFamiliesPageTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private ColourFamiliesPage ColourFamilies => new(Page);

    [Fact]
    public async Task ColourFamilies_AreThereFromTheStart()
    {
        await SignInAsync();

        await App.OpenAsync("/colour-families");

        await Expect(ColourFamilies.Names).ToHaveTextAsync(
        [
            "Beige", "Berry", "Black", "Blue", "Bronze", "Brown", "Burgundy", "Clear", "Coral", "Fuchsia", "Gold", "Green", "Grey",
            "Multicolour", "Nude", "Orange", "Peach", "Pink", "Plum", "Purple", "Red", "Silver", "Taupe", "Turquoise", "White", "Yellow"
        ]);
    }

    [Fact]
    public async Task Add_AColourFamilyOfYourOwn_CanBeChosenForAProduct()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/colour-families");

        await ColourFamilies.AddForm.Field("Name").FillAsync("Lilac");
        await ColourFamilies.AddForm.Button("Add colour family").ClickAsync();
        await App.ExpectMessageAsync("'Lilac' added.");

        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");
        await form.ChooseAsync("Colour family", "Lilac");
        await form.SaveAsync();
        (await user.GetProductAsync("Velvet Lipstick")).ColourFamily!.Name.Should().Be("Lilac");
    }

    [Fact]
    public async Task Rename_AlsoChangesTheProductsThatHaveIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red") });
        await App.OpenAsync("/colour-families");

        await ColourFamilies.ColourFamilies.Button("Rename Red").ClickAsync();
        var dialog = App.Dialog("Rename colour family");
        await dialog.FillAsync("Name", "Dark red");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Red' is now called 'Dark red'.");
        (await user.GetProductAsync("Velvet Lipstick")).ColourFamily!.Name.Should().Be("Dark red");
    }

    [Fact]
    public async Task Delete_TakesItOffTheProductsAndOffersItAgain()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red") });
        await App.OpenAsync("/colour-families");

        await ColourFamilies.ColourFamilies.Button("Delete Red").ClickAsync();
        var dialog = App.Dialog("Delete colour family");
        await Expect(dialog.Root).ToContainTextAsync("It comes off 1 product; the products themselves stay.");
        await dialog.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Red' deleted.");
        (await user.GetProductAsync("Velvet Lipstick")).ColourFamily.Should().BeNull();
        await Expect(ColourFamilies.Suggestion("Red")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ProductCount_OpensTheProductsOfThatColour()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { ColourFamilyKey = await user.GetColourFamilyKeyAsync("Red") });
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/colour-families");

        await ColourFamilies.ColourFamilies.Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "1 product", Exact = true })
            .ClickAsync();

        await App.ExpectProductsAsync("Velvet Lipstick");
        await Expect(App.Toolbar.Field("Colour family")).ToHaveValueAsync("Red");
    }

    [Fact]
    public async Task FirstProduct_FromTheDashboard_CanHaveAColourFamily()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/");
        await App.Button("Add your first product").ClickAsync();
        var form = App.Dialog("Add product");
        await Expect(form.Root.GetByText("could not be loaded")).ToHaveCountAsync(0);

        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await form.ChooseAsync("Category", "Lips");
        await form.ChooseAsync("Colour family", "Purple");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).ColourFamily!.Name.Should().Be("Purple");
    }
}
