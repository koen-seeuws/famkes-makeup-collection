namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// Stands in for the camera and for the browser's barcode reader, which differs between browsers and computers. The app
/// gets a real, empty video; which barcode is in front of the camera is up to the test.
/// </summary>
public sealed class FakeCamera
{
    private const string Script = """
        window.fakeCamera = { barcode: null, problem: null, track: null };

        navigator.mediaDevices.getUserMedia = async () => {
            const { problem } = window.fakeCamera;
            if (problem) throw new DOMException(problem.message, problem.name);

            const canvas = document.createElement("canvas");
            canvas.getContext("2d").fillRect(0, 0, canvas.width, canvas.height);
            const stream = canvas.captureStream();
            window.fakeCamera.track = stream.getVideoTracks()[0];
            return stream;
        };

        window.BarcodeDetector = class {
            static getSupportedFormats = async () => ["ean_13", "ean_8", "upc_a", "upc_e"];

            detect = async () => window.fakeCamera.barcode ? [{ rawValue: window.fakeCamera.barcode }] : [];
        };
        """;

    private readonly IPage _page;

    private FakeCamera(IPage page)
    {
        _page = page;
    }

    /// <summary>Gives the page this camera. Only works before the page is opened.</summary>
    public static async Task<FakeCamera> InstallAsync(IPage page)
    {
        await page.AddInitScriptAsync(Script);
        return new FakeCamera(page);
    }

    /// <summary>Holds something with this barcode in front of the camera.</summary>
    public Task ShowBarcodeAsync(string barcode) => _page.EvaluateAsync("barcode => window.fakeCamera.barcode = barcode", barcode);

    /// <summary>From now on the browser can't start the camera.</summary>
    /// <param name="error">The name of the browser's error, e.g. "NotAllowedError".</param>
    /// <param name="message">What Chrome says about it.</param>
    public Task BreakAsync(string error, string message) =>
        _page.EvaluateAsync("problem => window.fakeCamera.problem = problem", new { name = error, message });

    public Task RepairAsync() => _page.EvaluateAsync("() => window.fakeCamera.problem = null");

    /// <summary>Waits until the camera, which was started before, is no longer filming.</summary>
    public Task ExpectOffAsync() => _page.WaitForFunctionAsync("() => window.fakeCamera.track.readyState === 'ended'");

    /// <summary>Whether the camera is filming; it was started before.</summary>
    public Task<bool> IsOnAsync() => _page.EvaluateAsync<bool>("() => window.fakeCamera.track.readyState === 'live'");
}
