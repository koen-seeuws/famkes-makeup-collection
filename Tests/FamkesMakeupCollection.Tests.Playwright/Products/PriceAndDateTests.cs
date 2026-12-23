using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Products;

/// <summary>Typing prices and dates. The app writes them the Belgian way.</summary>
public sealed class PriceAndDateTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData("22,95", 22.95, "22,95")]
    [InlineData("22.95", 22.95, "22,95")]
    [InlineData("€ 1.250,5", 1250.5, "1250,50")]
    public async Task Price_WithACommaOrAPoint_IsKept(string typed, double expected, string shown)
    {
        var (user, form) = await OpenFormAsync(price: null);

        await form.FillAsync("Price paid", typed);
        await Expect(form.Field("Price paid")).ToHaveValueAsync(shown);
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchasePrice.Should().Be((decimal)expected);
    }

    [Fact]
    public async Task Price_OfAnExistingProduct_StaysTheSameWhenItIsNotTouched()
    {
        var (user, form) = await OpenFormAsync(price: 49m);

        await Expect(form.Field("Price paid")).ToHaveValueAsync("49,00");
        await form.FillAsync("Notes", "Soft.");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchasePrice.Should().Be(49m);
    }

    [Fact]
    public async Task Price_ThatCanNotBeRead_CanBeCorrectedOrEmptied()
    {
        var (user, form) = await OpenFormAsync(price: 49m);
        var problem = form.Root.GetByText("Enter an amount, e.g. 22,95.");

        await form.FillAsync("Price paid", "abc");
        await Expect(problem).ToBeVisibleAsync();
        await Expect(form.Field("Price paid")).ToHaveValueAsync("abc");
        await form.FillAsync("Price paid", "");
        await Expect(problem).ToBeHiddenAsync();
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchasePrice.Should().BeNull();
    }

    [Theory]
    [InlineData("15/03/2026")]
    [InlineData("15-3-26")]
    [InlineData("15032026")]
    public async Task Date_CanBeTyped(string typed)
    {
        var (user, form) = await OpenFormAsync(price: null);

        await form.FillAsync("Purchase date", typed);
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchaseDate.Should().Be(new DateOnly(2026, 3, 15));
    }

    [Fact]
    public async Task Date_ThatCanNotBeRead_CanBePickedInstead()
    {
        var (user, form) = await OpenFormAsync(price: null);
        var problem = form.Root.GetByText("Enter a date as dd/mm/yyyy.");

        await form.FillAsync("Purchase date", "last week");
        await form.Button("Save").ClickAsync();
        await Expect(problem).ToBeVisibleAsync();
        await Expect(form.Field("Purchase date")).ToBeFocusedAsync();

        await form.PickDayAsync("Purchase date", 1);
        await Expect(problem).ToBeHiddenAsync();
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchaseDate!.Value.Day.Should().Be(1);
    }

    [Fact]
    public async Task UnreadableText_InAFieldThatIsGone_DoesNotKeepTheFormFromBeingSaved()
    {
        var (user, form) = await OpenFormAsync(price: null);
        await form.FillAsync("Purchase date", "last week");
        await form.FillAsync("Price paid", "abc");

        await form.ChooseAsync("Status", "Wishlist");
        await form.SaveAsync();

        (await user.GetProductAsync("Velvet Lipstick")).PurchasePrice.Should().BeNull();
    }

    private async Task<(TestUser User, DialogElement Form)> OpenFormAsync(decimal? price)
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Product("Velvet Lipstick") with { PurchasePrice = price });
        await App.OpenAsync("/products");
        return (user, await App.OpenEditFormAsync("Velvet Lipstick"));
    }
}
