using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Tools;

public sealed class ToolDetailsTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Details_OfAnOwnedTool_ShowWhatWasFilledIn()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Lash Curler", ToolType.LashCurler) with
        {
            Brand = "Petalis",
            Model = "L-005",
            Colour = "Rose gold",
            PurchaseDate = new DateOnly(2024, 3, 9),
            RetailPrice = 49.90m,
            PurchasePrice = 24.95m,
            PurchaseOrigin = PurchaseOrigin.Secondhand,
            Notes = "Needs a new pad."
        });
        await App.OpenAsync("/tools");

        var details = await App.OpenDetailsAsync("Lash Curler");

        await Expect(details.Status).ToHaveTextAsync("Owned");
        await Expect(details.Detail("Type")).ToHaveTextAsync("Lash curler");
        await Expect(details.Detail("Brand")).ToHaveTextAsync("Petalis");
        await Expect(details.Detail("Model")).ToHaveTextAsync("L-005");
        await Expect(details.Detail("Colour")).ToHaveTextAsync("Rose gold");
        await Expect(details.Detail("Quantity")).ToHaveTextAsync("1");
        await Expect(details.Detail("Condition")).ToHaveTextAsync("Good");
        await Expect(details.Detail("Purchased")).ToHaveTextAsync("09/03/2024");
        await Expect(details.Detail("Price paid")).ToContainTextAsync("24,95");
        await Expect(details.Detail("Retail price")).ToHaveTextAsync("49,90 €");
        await Expect(details.Detail("Saved")).ToHaveTextAsync("24,95 € (50%)");
        await Expect(details.Detail("Origin")).ToHaveTextAsync("Secondhand");
        await Expect(details.Root.GetByText("Needs a new pad.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Details_OfSeveralTools_ShowThePriceOfAllTogether()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Powder Puff", ToolType.SpongeOrPuff) with { Quantity = 4, PurchasePrice = 60m });
        await App.OpenAsync("/tools");

        var details = await App.OpenDetailsAsync("Powder Puff");

        await Expect(details.Detail("Quantity")).ToHaveTextAsync("4");
        await Expect(details.Detail("Price paid (all together)")).ToContainTextAsync("60,00");
    }

    [Fact]
    public async Task Details_OfAToolOnTheWishlist_SayNothingAboutThePurchase()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush") with { Status = CollectionStatus.Wishlist });
        await App.OpenAsync("/tools");

        var details = await App.OpenDetailsAsync("Fan Brush");

        await Expect(details.Status).ToHaveTextAsync("Wishlist");
        await Expect(details.Detail("Type")).ToHaveTextAsync("Brush");
        foreach (var label in new[] { "Condition", "Purchased", "Price paid", "Origin" })
            await Expect(details.Detail(label)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edit_ChangesTheTool()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush") with { Brand = "Petalis", PurchasePrice = 15m });
        await App.OpenAsync("/tools");

        var form = await App.OpenEditFormAsync("Fan Brush");
        await form.FillAsync("Name", "Fan Brush Duo");
        await form.FillAsync("Brand", "Bloomly");
        await form.FillAsync("Quantity", "2");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Fan Brush Duo' updated.");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush Duo"]);
        (await user.GetToolAsync("Fan Brush Duo")).Should().BeEquivalentTo(new { Brand = "Bloomly", Quantity = 2, PurchasePrice = 15m });
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesTheTool()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"));
        await user.AddAsync(Items.Tool("Lash Curler"));
        await App.OpenAsync("/tools");

        var question = await App.AskToDeleteAsync("Fan Brush");
        await question.ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Fan Brush' deleted.");
        await Expect(App.Dialog("Fan Brush").Root).ToBeHiddenAsync();
        await Expect(App.ItemTitles).ToHaveTextAsync(["Lash Curler"]);
        await App.OpenAsync("/tools");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Lash Curler"]);
    }

    [Fact]
    public async Task Delete_Cancelled_KeepsTheTool()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Fan Brush"));
        await App.OpenAsync("/tools");

        var question = await App.AskToDeleteAsync("Fan Brush");
        await Expect(question.Root.GetByText("Are you sure you want to delete 'Fan Brush'?")).ToBeVisibleAsync();
        await question.ConfirmAsync("Cancel");

        await Expect(App.Dialog("Fan Brush").Button("Edit")).ToBeVisibleAsync();
        await App.OpenAsync("/tools");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Fan Brush"]);
    }
}
