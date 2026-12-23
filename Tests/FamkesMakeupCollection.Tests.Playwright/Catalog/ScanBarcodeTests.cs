using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Catalog;

public sealed class ScanBarcodeTests(TestEnvironment environment) : ScannerTest(environment)
{
    [Fact]
    public async Task Scan_AKnownProduct_FillsInTheForm()
    {
        var form = await OpenFormAsync();

        await ScanAsync(form, FakeCatalog.LipstickBarcode);

        await form.ExpectFilledInFromAsync("Velvet Kiss Lipstick");
        await Expect(form.LookupField()).ToHaveValueAsync(FakeCatalog.LipstickBarcode);
        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Kiss Lipstick");
        await Expect(form.Field("Brand")).ToHaveValueAsync("Bloomly");
        await Expect(form.Field("Category")).ToHaveValueAsync("Lips");
        await Expect(form.Field("Barcode")).ToHaveValueAsync(FakeCatalog.LipstickBarcode);
    }

    [Fact]
    public async Task Scan_AnUnknownProduct_KeepsTheBarcodeInTheForm()
    {
        const string barcode = "2000000000145";
        var form = await OpenFormAsync();

        await ScanAsync(form, barcode);

        await form.ExpectToTellAsync($"INCI API and Open Beauty Facts do not know barcode {barcode} yet, so fill it in by hand.");
        await Expect(form.Field("Barcode")).ToHaveValueAsync(barcode);
    }

    /// <summary>Also a code with letters in it, which would be searched for when it is typed in.</summary>
    [Theory]
    [InlineData("1234567")]
    [InlineData("LOT-A1234")]
    public async Task Scan_SomethingElseThanAProductBarcode_SaysWhatIsNeeded(string code)
    {
        var form = await OpenFormAsync();

        await ScanAsync(form, code);

        await form.ExpectToTellAsync($"'{code}' is not a product barcode. Enter the 8 to 14 digits under the stripes.");
        Environment.OpenBeautyFacts.Searches.Should().NotContain(code);
        await Expect(form.Field("Barcode")).ToHaveValueAsync("");
    }
}
