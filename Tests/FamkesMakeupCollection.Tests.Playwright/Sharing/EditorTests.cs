using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

public sealed class EditorTests(TestEnvironment environment) : SharingTest(environment)
{
    [Fact]
    public async Task Editor_IsToldWhoseCollectionItIs()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);

        await OpenCollectionOfAsync(owner, "/products");

        await Expect(SharedCollection.Banner).ToHaveTextAsync(
            $"This is the collection of {owner.Name}. You can change it: they see what you do.");
    }

    [Fact]
    public async Task Editor_SeesPricesAndNotes()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 39.95m, Notes = "From the flea market." });

        await OpenCollectionOfAsync(owner, "/products");
        await Expect(App.Item("Velvet Lipstick").Price).ToContainTextAsync("39,95");
        await Expect(App.Item("Velvet Lipstick").NotesIcon).ToBeVisibleAsync();
        var details = await App.OpenDetailsAsync("Velvet Lipstick");

        await Expect(details.Detail("Price paid")).ToContainTextAsync("39,95");
        await Expect(details.Root.GetByText("From the flea market.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Editor_SeesTotalSpentOnTheDashboard()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = 39.95m });

        await OpenCollectionOfAsync(owner, "/");

        await Expect(new DashboardPage(Page).Stat("Total spent").Value).ToContainTextAsync("39,95");
    }

    [Fact]
    public async Task Editor_AddingAProduct_AddsItToTheCollectionOfTheOwner()
    {
        var (owner, editor) = await SignInAsMemberAsync(CollectionRole.Editor);
        await OpenCollectionOfAsync(owner, "/products");

        await App.Button("Add product").ClickAsync();
        var dialog = App.Dialog("Add product");
        await dialog.FillAsync("Name", "Velvet Lipstick");
        await dialog.FillAsync("Brand", "Bloomly");
        await dialog.ChooseAsync("Category", "Lips");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' added.");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick"]);
        (await owner.GetProductsAsync()).Should().ContainSingle(product => product.Name == "Velvet Lipstick");
        (await editor.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Editor_CanChangeAProduct()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await OpenCollectionOfAsync(owner, "/products");

        var dialog = await App.OpenEditFormAsync("Velvet Lipstick");
        await dialog.FillAsync("Notes", "Lent to Lotte.");
        await dialog.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Lipstick' updated.");
        (await owner.GetProductAsync("Velvet Lipstick")).Notes.Should().Be("Lent to Lotte.");
    }

    [Fact]
    public async Task Editor_ChoosesFromTheLabelsOfTheOwner()
    {
        var (owner, editor) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddLabelsAsync("Vegan");
        await editor.AddLabelsAsync("Holy grail");
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await OpenCollectionOfAsync(owner, "/products");

        var dialog = await App.OpenEditFormAsync("Velvet Lipstick");
        await dialog.Field("Labels").ClickAsync();
        await Expect(dialog.ListOptions).ToHaveTextAsync(["Vegan"]);
        await dialog.ListOption("Vegan").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await dialog.SaveAsync();

        (await owner.GetProductAsync("Velvet Lipstick")).Labels.Select(label => label.Name).Should().Equal("Vegan");
    }

    [Fact]
    public async Task Editor_CanDeleteAProduct()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await OpenCollectionOfAsync(owner, "/products");

        await App.Item("Velvet Lipstick").DeleteButton.ClickAsync();
        await App.Dialog("Delete").ConfirmAsync("Delete");

        await App.ExpectMessageAsync("'Velvet Lipstick' deleted.");
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
        (await owner.GetProductsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Editor_CanMoveAProductFromTheWishlistToTheCollection()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Editor);
        await owner.AddAsync(Items.Product("Silk Blush") with { Status = CollectionStatus.Wishlist });
        await OpenCollectionOfAsync(owner, "/wishlist");

        await App.Item("Silk Blush").GotItButton.ClickAsync();
        await App.Dialog("Got it!").ConfirmAsync("Add to collection");

        await App.ExpectMessageAsync("'Silk Blush' is now part of the collection!");
        (await owner.GetProductAsync("Silk Blush")).Status.Should().Be(CollectionStatus.Owned);
    }
}
