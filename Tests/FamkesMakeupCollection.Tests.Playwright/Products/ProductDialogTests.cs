using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

/// <summary>How the dialog with the details and the form behaves; the one of a tool does the same.</summary>
public sealed class ProductDialogTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Form_IsNotLostByClickingNextToItOrPressingEscape()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        await form.FillAsync("Name", "Velvet Lipstick");

        await form.ClickNextToItAsync();
        await Page.Keyboard.PressAsync("Escape");

        // Closing takes a moment, so something else has to work first.
        await form.FillAsync("Brand", "Bloomly");
        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Lipstick");
    }

    [Fact]
    public async Task FormOfAnExistingProduct_IsNotLostEither()
    {
        var details = await OpenDetailsAsync();
        await details.EditAsync();
        await details.FillAsync("Notes", "Still typing.");

        await details.ClickNextToItAsync();
        await Page.Keyboard.PressAsync("Escape");

        await details.FillAsync("Shade", "04 Rosewood");
        await Expect(details.Field("Notes")).ToHaveValueAsync("Still typing.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Details_CloseByClickingNextToThemOrPressingEscape(bool click)
    {
        var details = await OpenDetailsAsync();
        await Expect(details.Button("Edit")).ToBeVisibleAsync();

        if (click)
            await details.ClickNextToItAsync();
        else
            await Page.Keyboard.PressAsync("Escape");

        await Expect(details.Root).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Edit_KeepsTheFocusInTheDialog()
    {
        var details = await OpenDetailsAsync();

        await details.EditAsync();

        await Expect(details.Root.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { Name = "Edit", Exact = true })).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Save_WithFieldsThatAreNotRight_GoesToTheFirstOfThem()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.Field("Notes").ScrollIntoViewIfNeededAsync();

        await form.Button("Save").ClickAsync();

        await Expect(form.Field("Brand")).ToBeFocusedAsync();
        await Expect(form.Field("Brand")).ToBeInViewportAsync();
    }

    [Fact]
    public async Task LookUp_AfterTryingToSave_NoLongerAsksForWhatItFilledIn()
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        await form.Button("Save").ClickAsync();
        await Expect(form.Root.GetByText("Enter a name.")).ToBeVisibleAsync();

        await form.LookUpAsync(FakeCatalog.LipstickBarcode);
        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");

        foreach (var problem in new[] { "Enter a name.", "Enter a brand.", "Choose a category." })
            await Expect(form.Root.GetByText(problem)).ToBeHiddenAsync();
    }

    [Fact]
    public async Task ChangingToTheWishlist_TellsWhatIsRemoved()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 49m, PurchaseDate = new DateOnly(2026, 3, 15) });
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Velvet Lipstick");

        await form.ChooseAsync("Status", "Wishlist");
        await Expect(form.Root.GetByText("Removed when you save, as you don't have it yet: price paid, purchase date.")).ToBeVisibleAsync();

        await form.ChooseAsync("Status", "Owned");
        await Expect(form.Field("Price paid")).ToHaveValueAsync("49,00");
    }

    private async Task<DialogElement> OpenDetailsAsync()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/products");
        return await App.OpenDetailsAsync("Velvet Lipstick");
    }
}
