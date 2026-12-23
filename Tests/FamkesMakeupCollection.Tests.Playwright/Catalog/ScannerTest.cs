using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Catalog;

/// <summary>A test in which somebody who is signed in scans barcodes with a <see cref="FakeCamera"/>.</summary>
public abstract class ScannerTest(TestEnvironment environment) : PlaywrightTest(environment)
{
    protected FakeCamera Camera { get; private set; } = default!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Camera = await FakeCamera.InstallAsync(Page);
        await SignInAsync();
    }

    protected Task<DialogElement> OpenFormAsync() => App.OpenAddFormAsync("/products", "Add product");

    protected async Task ScanAsync(DialogElement form, string barcode)
    {
        await Camera.ShowBarcodeAsync(barcode);
        await form.Button("Scan barcode").ClickAsync();
    }
}
