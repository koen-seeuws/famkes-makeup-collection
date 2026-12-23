using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Catalog;

public sealed class CameraTests(TestEnvironment environment) : ScannerTest(environment)
{
    private const string Instructions = "Hold the barcode inside the frame.";

    [Fact]
    public async Task Scan_WithoutABarcodeInSight_KeepsTheCameraOnUntilThereIsOne()
    {
        var form = await OpenFormAsync();
        await form.Button("Scan barcode").ClickAsync();
        await form.ExpectToTellAsync(Instructions);
        (await Camera.IsOnAsync()).Should().BeTrue();

        await Camera.ShowBarcodeAsync(FakeCatalog.LipstickBarcode);

        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Kiss Lipstick");
        await Expect(form.Button("Close camera")).ToHaveCountAsync(0);
        await Camera.ExpectOffAsync();
    }

    [Fact]
    public async Task CloseCamera_TurnsItOffAndGoesBackToTheForm()
    {
        var form = await OpenFormAsync();
        await form.Button("Scan barcode").ClickAsync();
        await form.ExpectToTellAsync(Instructions);

        await form.Button("Close camera").ClickAsync();

        await Expect(form.Root.GetByText(Instructions)).ToHaveCountAsync(0);
        await Expect(form.Field("Name")).ToBeVisibleAsync();
        await Camera.ExpectOffAsync();
    }

    [Fact]
    public async Task CancelTheForm_WhileScanning_TurnsTheCameraOff()
    {
        var form = await OpenFormAsync();
        await form.Button("Scan barcode").ClickAsync();
        await form.ExpectToTellAsync(Instructions);

        await form.ConfirmAsync("Cancel");

        await Camera.ExpectOffAsync();
    }

    [Theory]
    [InlineData("NotAllowedError", "Permission denied",
        "The camera is blocked. Allow camera access for this site in your browser, then try again.")]
    [InlineData("NotFoundError", "Requested device not found", "No camera was found on this device.")]
    [InlineData("NotReadableError", "Could not start video source", "The camera is in use by another app. Close it and try again.")]
    [InlineData("AbortError", "Starting videoinput failed", "The camera could not be started. Type the digits under the barcode instead.")]
    public async Task Scan_WhenTheCameraDoesNotStart_ExplainsWhy(string error, string browserMessage, string explanation)
    {
        var form = await OpenFormAsync();
        await Camera.BreakAsync(error, browserMessage);

        await form.Button("Scan barcode").ClickAsync();

        await form.ExpectToTellAsync(explanation);
        await Expect(form.Button("Try again")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TryAgain_OnceTheCameraIsAllowed_Scans()
    {
        var form = await OpenFormAsync();
        await Camera.BreakAsync("NotAllowedError", "Permission denied");
        await ScanAsync(form, FakeCatalog.LipstickBarcode);
        await Expect(form.Button("Try again")).ToBeVisibleAsync();

        await Camera.RepairAsync();
        await form.Button("Try again").ClickAsync();

        await Expect(form.Field("Name")).ToHaveValueAsync("Velvet Kiss Lipstick");
    }
}
