using System.Text.RegularExpressions;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

/// <summary>
/// A test in a browser window of its own. When it fails, a trace of everything that happened is kept in the folder
/// "playwright-traces" next to the test project's output; open it on https://trace.playwright.dev.
/// </summary>
public abstract partial class PlaywrightTest : IAsyncLifetime
{
    private readonly List<IDisposable> _users = [];

    protected PlaywrightTest(TestEnvironment environment)
    {
        Environment = environment;
    }

    protected TestEnvironment Environment { get; }

    /// <summary>The browser window's cookies and settings, which other tests don't share.</summary>
    protected IBrowserContext Context { get; private set; } = default!;

    protected IPage Page { get; private set; } = default!;

    /// <summary>What is on <see cref="Page"/>, in terms of the app.</summary>
    protected AppPage App { get; private set; } = default!;

    public virtual async ValueTask InitializeAsync()
    {
        Context = await Environment.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = Environment.App.BaseUrl,
            Locale = "en-BE",
            ReducedMotion = ReducedMotion.Reduce,
            ViewportSize = new ViewportSize { Width = 1400, Height = 1000 }
        });
        await Context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true });
        await Context.RouteAsync(Internet(), AnswerForTheInternetAsync);
        Page = await Context.NewPageAsync();
        App = new AppPage(Page);
        Page.SetDefaultTimeout(TestEnvironment.Timeout);
    }

    public virtual async ValueTask DisposeAsync()
    {
        var failed = TestContext.Current.TestState?.Result == TestResult.Failed;
        try
        {
            // Blazor shows this bar when a component threw something nobody handled.
            if (!failed)
                await Expect(Page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
        }
        catch (PlaywrightException)
        {
            failed = true;
            throw;
        }
        finally
        {
            await Context.Tracing.StopAsync(new TracingStopOptions { Path = failed ? TracePath() : null });
            await Context.CloseAsync();
            _users.ForEach(user => user.Dispose());
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Creates an account and signs the browser in with it.</summary>
    protected async Task<TestUser> SignInAsync(string firstName = "Emma", bool isAdmin = false)
    {
        var user = await CreateUserAsync(firstName, isAdmin);
        await SignInAsync(user);
        return user;
    }

    /// <summary>Signs the browser in with an existing account, instead of the one it was signed in with.</summary>
    protected Task SignInAsync(TestUser user) => Context.AddCookiesAsync([user.LoginCookie]);

    /// <summary>Creates an account, without signing the browser in.</summary>
    protected async Task<TestUser> CreateUserAsync(string firstName, bool isAdmin = false)
    {
        var user = await TestUser.CreateAsync(Environment.App, firstName, isAdmin);
        _users.Add(user);
        return user;
    }

    /// <summary>
    /// Tests don't depend on the internet: pictures on other websites are made up, and e.g. fonts are left out. Unlike
    /// everything on the internet, the app itself doesn't use HTTPS here.
    /// </summary>
    private static Task AnswerForTheInternetAsync(IRoute route) => new Uri(route.Request.Url).Host == TestPictures.Host
        ? route.FulfillAsync(new RouteFulfillOptions { ContentType = "image/png", BodyBytes = TestPictures.Red })
        : route.AbortAsync();

    private static string TracePath()
    {
        var name = NotInFileNames().Replace(TestContext.Current.Test?.TestDisplayName ?? "test", "_");
        return Path.Combine(AppContext.BaseDirectory, "playwright-traces", $"{name[..Math.Min(name.Length, 150)]}.zip");
    }

    [GeneratedRegex("^https://")]
    private static partial Regex Internet();

    [GeneratedRegex(@"[^\w.-]+")]
    private static partial Regex NotInFileNames();
}
