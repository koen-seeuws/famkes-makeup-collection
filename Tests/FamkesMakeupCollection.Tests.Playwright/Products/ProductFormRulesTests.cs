using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

public sealed class ProductFormRulesTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData("Price paid", "1000001", "Enter an amount up to 1.000.000.")]
    [InlineData("Retail price", "about 20", "Enter an amount, e.g. 22,95.")]
    [InlineData("Price paid", "about 20", "Enter an amount, e.g. 22,95.")]
    [InlineData("Purchase date", "31/02/2026", "Enter a date as dd/mm/yyyy.")]
    [InlineData("Purchase date", "01/01/2100", "This day is yet to come.")]
    [InlineData("Barcode", "1234567", "This is not a barcode. Enter the 8 to 14 digits under the stripes.")]
    [InlineData("Barcode", "123456789012345", "This is not a barcode. Enter the 8 to 14 digits under the stripes.")]
    [InlineData("Name", "", "Enter a name.")]
    [InlineData("Brand", "", "Enter a brand.")]
    public async Task Save_WithSomethingThatIsNotAllowed_SaysWhatIs(string field, string value, string problem)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        var form = await OpenFormAsync("Velvet Lipstick");

        await form.FillAsync("Notes", "Not saved.");
        await form.FillAsync(field, value);
        await form.Button("Save").ClickAsync();

        await Expect(form.Root.GetByText(problem)).ToBeVisibleAsync();
        (await user.GetProductAsync("Velvet Lipstick")).Notes.Should().BeNull();
    }

    [Theory]
    [InlineData("Quantity", "0", "1")]
    [InlineData("Quantity", "100", "99")]
    [InlineData("Period after opening (months)", "0", "1")]
    [InlineData("Period after opening (months)", "61", "60")]
    public async Task Number_OutsideTheLimits_BecomesTheNearestOneAllowed(string field, string typed, string expected)
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");

        await form.FillAsync(field, typed);

        await Expect(form.Field(field)).ToHaveValueAsync(expected);
    }

    [Fact]
    public async Task Quantity_OfMoreThanOne_AsksThePriceOfAllTogether()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        var hint = form.Root.GetByText("For all of them together");
        await Expect(form.Field("Price paid")).ToBeVisibleAsync();
        await Expect(hint).ToBeHiddenAsync();

        await form.FillAsync("Quantity", "2");

        await Expect(hint).ToBeVisibleAsync();
        await Expect(form.Root.GetByText("What they normally cost in the shop, all together")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Barcode_WithSpacesAndDashes_KeepsTheDigits()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        var form = await OpenFormAsync("Velvet Lipstick");

        await form.FillAsync("Barcode", "2 000000-000237");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).Barcode.Should().Be("2000000000237");
    }

    [Fact]
    public async Task Labels_AtTheMaximum_NoMoreCanBeChosen()
    {
        var user = await SignInAsync();
        var names = Enumerable.Range(1, CollectionItemLimits.MaxLabels + 1).Select(number => $"Label {number:00}").ToArray();
        var labels = await user.AddLabelsAsync(names);
        await user.AddAsync(Items.Product("Velvet Lipstick") with { LabelKeys = labels.Take(CollectionItemLimits.MaxLabels).ToList() });
        var form = await OpenFormAsync("Velvet Lipstick");
        await form.Field("Labels").ClickAsync();
        await Expect(form.ListOption(names[^1])).ToHaveAttributeAsync("aria-disabled", "true");

        await form.ListOption(names[0]).ClickAsync();

        await Expect(form.ListOption(names[^1])).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await form.ListOption(names[^1]).ClickAsync();
        await Expect(form.Field("Labels")).ToHaveValueAsync(string.Join(", ", names[1..]));
    }

    [Fact]
    public async Task Labels_WhenThereAreNone_SaysWhereToAddThem()
    {
        await SignInAsync();

        var form = await App.OpenAddFormAsync("/products", "Add product");

        await Expect(form.Field("Labels")).ToBeDisabledAsync();
        await Expect(form.Root.GetByText("You have no labels yet. Add them on the page Labels.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Origin_ChosenAgain_IsUnknown()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");

        await form.Option("Gift").ClickAsync();
        await Expect(form.Option("Gift")).ToBeCheckedAsync();
        await form.Option("New").ClickAsync();
        await Expect(form.Option("Gift")).Not.ToBeCheckedAsync();
        await form.Option("New").ClickAsync();

        await Expect(form.Option("New")).Not.ToBeCheckedAsync();
    }

    private async Task<DialogElement> OpenFormAsync(string product)
    {
        await App.OpenAsync("/products");
        return await App.OpenEditFormAsync(product);
    }
}
