using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

[assembly: AssemblyFixture(typeof(TestEnvironment))]

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

/// <summary>
/// What all tests share: one running app and one browser. Tests can still run at the same time, as each of them signs in
/// with new accounts (<see cref="TestUser"/>) in a browser window of its own.
/// </summary>
/// <remarks>
/// To see what happens, set the environment variable HEADED=1. BROWSER_CHANNEL=chrome uses the installed Chrome rather
/// than Playwright's own Chromium.
/// </remarks>
public sealed class TestEnvironment : IAsyncLifetime
{
    /// <summary>
    /// How many milliseconds something may take before the test fails. Showing the first page takes longest: the browser
    /// downloads and starts .NET, at the same time as in other tests.
    /// </summary>
    public const float Timeout = 30_000;

    private IPlaywright _playwright = default!;

    public FakeCatalogServer Catalog { get; } = new();
    public FakeOpenBeautyFactsServer OpenBeautyFacts { get; } = new();
    public FakeMakeupApiServer MakeupApi { get; } = new();
    public FakeResendServer Resend { get; } = new();
    public AppServer App { get; private set; } = default!;
    public IBrowser Browser { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        SetDefaultExpectTimeout(Timeout);

        await Catalog.StartAsync();
        await OpenBeautyFacts.StartAsync();
        await MakeupApi.StartAsync();
        await Resend.StartAsync();
        App = new AppServer(Catalog, OpenBeautyFacts, MakeupApi, Resend);
        App.StartServer();
        await App.CreateAdminRoleAsync();

        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
            Channel = Environment.GetEnvironmentVariable("BROWSER_CHANNEL")
        });
    }

    public async ValueTask DisposeAsync()
    {
        await Browser.DisposeAsync();
        _playwright.Dispose();
        await App.DisposeAsync();
        await Catalog.DisposeAsync();
        await OpenBeautyFacts.DisposeAsync();
        await MakeupApi.DisposeAsync();
        await Resend.DisposeAsync();
    }
}
