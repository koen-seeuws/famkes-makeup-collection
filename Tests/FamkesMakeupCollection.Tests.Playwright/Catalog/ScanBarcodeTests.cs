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

        await form.ExpectToTellAsync($"INCI API does not know barcode {barcode} yet, so fill it in by hand.");
        await Expect(form.Field("Barcode")).ToHaveValueAsync(barcode);
    }

    [Fact]
    public async Task Scan_SomethingElseThanAProductBarcode_SaysWhatIsNeeded()
    {
        var form = await OpenFormAsync();

        await ScanAsync(form, "1234567");

        await form.ExpectToTellAsync("'1234567' is not a product barcode. Enter the 8 to 14 digits under the stripes.");
        await Expect(form.Field("Barcode")).ToHaveValueAsync("");
    }
}
