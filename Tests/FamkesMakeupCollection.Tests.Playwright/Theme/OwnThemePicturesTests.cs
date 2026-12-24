using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Theme;

/// <summary>Uses an app of its own: pictures in the folder of the one all tests share would show up in other tests.</summary>
public sealed class OwnThemePicturesTests : PlaywrightTest
{
    private readonly AppServer _ownApp;

    public OwnThemePicturesTests(TestEnvironment environment) : base(environment)
    {
        _ownApp = new AppServer(environment.Catalog, environment.OpenBeautyFacts, environment.MakeupApi, environment.Resend);
    }

    private ILocator Welcome => Page.ThemePicture("welcome");

    public override async ValueTask InitializeAsync()
    {
        _ownApp.StartServer();
        Directory.CreateDirectory(_ownApp.ThemeFolder);
        await base.InitializeAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _ownApp.DisposeAsync();
        }
    }

    [Fact]
    public async Task OwnPicture_AddedWhileTheAppRuns_ReplacesTheBuiltInOne()
    {
        await OpenSignInPageAsync();
        await Welcome.ExpectToBeLoadedAsync();

        await AddAsync("welcome.png", TestPictures.Green);
        await OpenSignInPageAsync();

        await Welcome.ExpectToShowAsync(TestPictures.Green);
    }

    [Fact]
    public async Task OwnPicture_Changed_IsShownRightAway()
    {
        await AddAsync("welcome.png", TestPictures.Green);
        await OpenSignInPageAsync();
        await Welcome.ExpectToShowAsync(TestPictures.Green);

        await AddAsync("welcome.png", TestPictures.Blue);
        await OpenSignInPageAsync();

        await Welcome.ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task OwnPicture_InTheApp_IsShownOnThePageItIsFor()
    {
        await AddAsync("logo.png", TestPictures.Green);
        await AddAsync("empty.png", TestPictures.Blue);
        var account = new NewAccount();
        var registerPage = new RegisterPage(Page);
        await registerPage.OpenAsync(await _ownApp.CreateInviteAsync(emailedTo: account.Email));

        await registerPage.SubmitAsync(account);

        await Expect(App.Heading).ToHaveTextAsync("Dashboard");
        await Page.ThemePicture("logo").ExpectToShowAsync(TestPictures.Green);
        await Page.ThemePicture("empty").ExpectToShowAsync(TestPictures.Blue);
    }

    [Fact]
    public async Task OwnPicture_ThatIsNoPicture_KeepsTheBuiltInOneAndSaysSoInTheLogs()
    {
        await AddAsync("welcome.png", "Not a picture."u8.ToArray());

        var response = await Page.RunAndWaitForResponseAsync(OpenSignInPageAsync, response => response.Url.EndsWith("/theme/welcome", StringComparison.Ordinal));

        (await response.HeaderValueAsync("content-type")).Should().Be("image/svg+xml");
        await Welcome.ExpectToBeLoadedAsync();
        _ownApp.Logs.Messages.Should().ContainSingle(message => message.Contains("welcome.png"))
            .Which.Should().Contain("is not shown: it is not really of the kind image/png.");
    }

    private Task OpenSignInPageAsync() => new SignInPage(Page).OpenAsync(_ownApp);

    /// <summary>Adds a file to the folder with one's own pictures, or replaces it.</summary>
    private Task AddAsync(string name, byte[] content) => File.WriteAllBytesAsync(Path.Combine(_ownApp.ThemeFolder, name), content);
}
