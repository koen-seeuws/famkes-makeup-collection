using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Labels;

public sealed class LabelsPageTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private LabelsPage Labels => new(Page);

    [Fact]
    public async Task Add_ShowsTheLabelsInOrder()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/labels");
        await Expect(Labels.Labels.Root.GetByText("You have no labels yet.")).ToBeVisibleAsync();

        await Labels.AddAsync("  Holy grail ");
        await App.ExpectMessageAsync("'Holy grail' added.");
        await Expect(Labels.AddForm.Field("Name")).ToHaveValueAsync("");
        await Labels.AddAsync("For parties");

        await Expect(Labels.Names).ToHaveTextAsync(["For parties", "Holy grail"]);
        (await user.GetLabelsAsync()).Select(label => label.Name).Should().Equal("For parties", "Holy grail");
    }

    [Fact]
    public async Task Add_WithoutAName_SaysWhatIsMissing()
    {
        await SignInAsync();
        await App.OpenAsync("/labels");

        await Labels.AddForm.Button("Add label").ClickAsync();

        await Expect(Labels.AddForm.Root.GetByText("Enter a name.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Add_ANameThatIsAlreadyThere_IsRefusedAndKeepsWhatWasTyped()
    {
        var user = await SignInAsync();
        await user.AddLabelsAsync("Vegan");
        await App.OpenAsync("/labels");

        await Labels.AddAsync("vegan");

        await App.ExpectMessageAsync("There already is a label 'Vegan'.");
        await Expect(Labels.Names).ToHaveTextAsync(["Vegan"]);
        await Expect(Labels.AddForm.Field("Name")).ToHaveValueAsync("vegan");
    }

    [Fact]
    public async Task Add_ACommonLabel_TakesOneClick()
    {
        await SignInAsync();
        await App.OpenAsync("/labels");

        await Labels.Suggestion("Cruelty-free").ClickAsync();

        await Expect(Labels.Names).ToHaveTextAsync(["Cruelty-free"]);
        await Expect(Labels.Suggestion("Cruelty-free")).ToHaveCountAsync(0);
        await Expect(Labels.Suggestion("Vegan")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Rename_AlsoChangesTheProductsThatHaveIt()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = await user.AddLabelsAsync("Partys") });
        await App.OpenAsync("/labels");

        await Labels.Labels.Button("Rename Partys").ClickAsync();
        var dialog = App.Dialog("Rename label");
        await Expect(dialog.Field("Name")).ToHaveValueAsync("Partys");
        await dialog.FillAsync("Name", "For parties");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Partys' is now called 'For parties'.");
        await Expect(Labels.Names).ToHaveTextAsync(["For parties"]);
        (await user.GetProductAsync("Velvet Lipstick")).Labels.Select(label => label.Name).Should().Equal("For parties");
    }

    [Fact]
    public async Task Delete_TakesItOffTheProductsButKeepsThem()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = await user.AddLabelsAsync("Vegan", "For parties") });
        await App.OpenAsync("/labels");

        await Labels.Labels.Button("Delete Vegan").ClickAsync();
        var dialog = App.Dialog("Delete label");
        await Expect(dialog.Root).ToContainTextAsync("It comes off 1 product; the products themselves stay.");
        await dialog.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Vegan' deleted.");
        await Expect(Labels.Names).ToHaveTextAsync(["For parties"]);
        (await user.GetProductAsync("Velvet Lipstick")).Labels.Select(label => label.Name).Should().Equal("For parties");
    }

    [Fact]
    public async Task ProductCount_OpensTheProductsWithTheLabel()
    {
        var user = await SignInAsync();
        var labels = await user.AddLabelsAsync("Vegan", "For parties");
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = [labels[0]] });
        await user.AddAsync(Items.Product("Silk Blush"));
        await App.OpenAsync("/labels");
        await Expect(Labels.Row("For parties")).ToContainTextAsync("No products");

        await Labels.Row("Vegan").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "1 product", Exact = true }).ClickAsync();

        await App.ExpectProductsAsync("Velvet Lipstick");
        await Expect(App.Toolbar.Field("Labels")).ToHaveValueAsync("Vegan");
    }

    [Fact]
    public async Task Labels_OfSomebodyElse_AreNotShown()
    {
        var other = await CreateUserAsync("Sofie");
        await other.AddLabelsAsync("Vegan");
        await SignInAsync();

        await App.OpenAsync("/labels");

        await Expect(Labels.Labels.Root.GetByText("You have no labels yet.")).ToBeVisibleAsync();
        await Expect(Labels.Names).ToHaveCountAsync(0);
    }
}
