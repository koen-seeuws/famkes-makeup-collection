using System.Text.Json;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Catalog;

/// <summary>A product that INCI API doesn't know yet can be suggested to it. Every test has a barcode of its own.</summary>
public sealed class SuggestProductTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private const string Thanks = "Thank you! INCI API checks it first, so it can take a while before it is found.";

    [Fact]
    public async Task Suggest_SendsTheBarcodeNameAndBrand_AndNothingElse()
    {
        const string barcode = "2000000000121";
        var form = await LookUpUnknownAsync(barcode);
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await form.FillAsync("Shade", "04 Rosewood");
        await form.FillAsync("Notes", "A present.");

        await form.ExpectToTellAsync("Want others to find it too? This sends the barcode, the name and the brand to INCI API, nothing else.");
        Environment.Catalog.Suggestions.Should().NotContainKey(barcode);
        await form.SuggestButton().ClickAsync();

        await form.ExpectToTellAsync(Thanks);
        await Expect(form.SuggestButton()).ToHaveCountAsync(0);
        using var suggestion = JsonDocument.Parse(Environment.Catalog.Suggestions[barcode]);
        suggestion.RootElement.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.GetString())
            .Should().BeEquivalentTo(new Dictionary<string, string> { ["barcode"] = barcode, ["name"] = "Velvet Lipstick", ["brand"] = "Bloomly" });
    }

    [Fact]
    public async Task Suggest_WithoutANameAndBrand_IsNotPossibleYet()
    {
        const string hint = "Once you have filled in the name and the brand, you can suggest the product to INCI API here.";
        var form = await LookUpUnknownAsync("2000000000138");
        await form.ExpectToTellAsync(hint);
        await Expect(form.SuggestButton()).ToHaveCountAsync(0);

        await form.FillAsync("Name", "Velvet Lipstick");
        await form.ExpectToTellAsync(hint);
        await form.FillAsync("Brand", "Bloomly");

        await Expect(form.SuggestButton()).ToBeVisibleAsync();
        await Expect(form.Root.GetByText(hint)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Suggest_ABarcodeThatInciApiRefuses_SaysWhy()
    {
        var form = await LookUpUnknownAsync(FakeCatalog.RefusedBarcode);
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");

        await form.SuggestButton().ClickAsync();

        await form.ExpectToTellAsync("INCI API could not take the suggestion: This barcode is not allowed.");
        await Expect(form.Root.GetByText(Thanks)).ToHaveCountAsync(0);
        await Expect(form.SuggestButton()).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Suggest_AfterLookingUpAKnownProduct_IsNoLongerOffered()
    {
        var form = await LookUpUnknownAsync("2000000000152");
        await form.FillAsync("Name", "Velvet Lipstick");
        await form.FillAsync("Brand", "Bloomly");
        await Expect(form.SuggestButton()).ToBeVisibleAsync();

        await form.LookUpAsync(FakeCatalog.LipstickBarcode);

        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await Expect(form.SuggestButton()).ToHaveCountAsync(0);
    }

    /// <summary>Looks a barcode up that INCI API doesn't know, in the form for a new product.</summary>
    private async Task<DialogElement> LookUpUnknownAsync(string barcode)
    {
        await SignInAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");
        await form.LookUpAsync(barcode);
        await form.ExpectToTellAsync($"INCI API and Open Beauty Facts do not know barcode {barcode} yet");
        return form;
    }
}
