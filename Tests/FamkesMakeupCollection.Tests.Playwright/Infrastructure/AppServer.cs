using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Presentation.Server;
using FamkesMakeupCollection.Presentation.Server.Controllers;
using FamkesMakeupCollection.Tests.Playwright.Fakes;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

/// <summary>
/// The real server and browser app on a free local port, with an empty database and picture folders of its own. Only what
/// is on the internet is replaced: INCI API by <see cref="FakeCatalogServer"/>, Open Beauty Facts by
/// <see cref="FakeOpenBeautyFactsServer"/>, Makeup API by <see cref="FakeMakeupApiServer"/>, Resend by
/// <see cref="FakeResendServer"/>, and other websites by <see cref="FakePictureDownloadService"/>.
/// </summary>
/// <remarks>Any class of the server tells the base class which app to start: "Program" is also the browser app's.</remarks>
public sealed class AppServer : WebApplicationFactory<ProductsController>
{
    private readonly string _dataFolder = Directory.CreateTempSubdirectory("famkes-makeup-collection-tests-").FullName;
    private readonly FakeCatalogServer _catalog;
    private readonly FakeOpenBeautyFactsServer _openBeautyFacts;
    private readonly FakeMakeupApiServer _makeupApi;
    private readonly FakeResendServer _resend;

    public AppServer(FakeCatalogServer catalog, FakeOpenBeautyFactsServer openBeautyFacts, FakeMakeupApiServer makeupApi,
        FakeResendServer resend)
    {
        _catalog = catalog;
        _openBeautyFacts = openBeautyFacts;
        _makeupApi = makeupApi;
        _resend = resend;
        UseKestrel(0);
    }

    /// <summary>Everything the server logged, e.g. the link to create the first administrator.</summary>
    public RecordedLogs Logs { get; } = new();

    private string ConnectionString => $"Data Source={Path.Combine(_dataFolder, "makeup.db")}";

    /// <summary>"localhost" rather than an IP address: browsers only allow the camera and clipboard there without HTTPS.</summary>
    public string BaseUrl => $"http://localhost:{ClientOptions.BaseAddress.Port}";

    /// <summary>Where one's own pictures for the look of the app go. It doesn't exist yet, so the built-in ones are shown.</summary>
    public string ThemeFolder => Path.Combine(_dataFolder, "theme");

    /// <summary>The app itself only does this once somebody accepts the invite for the first administrator.</summary>
    public async Task CreateAdminRoleAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(AccountRoles.Admin));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The app uses SQLite in development, and PostgreSQL otherwise.
        builder.UseEnvironment("Development");

        // These win from appsettings.json and from the developer's own user secrets.
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("PictureStorage:Provider", nameof(PictureStorageProvider.Disk));
        builder.UseSetting("PictureStorage:Disk:Path", Path.Combine(_dataFolder, "pictures"));
        builder.UseSetting("PublicBaseUrl", "");
        builder.UseSetting("Culture", "en-BE");
        builder.UseSetting("Theme:PicturesPath", ThemeFolder);
        builder.UseSetting("InciApi:ApiKey", FakeCatalogServer.ApiKey);
        builder.UseSetting("InciApi:BaseUrl", _catalog.Url);
        builder.UseSetting("OpenBeautyFacts:BaseUrl", _openBeautyFacts.Url);
        builder.UseSetting("MakeupApi:BaseUrl", _makeupApi.Url);
        builder.UseSetting("Resend:ApiKey", "test");
        builder.UseSetting("Resend:From", "Famke's Makeup Collection <makeup@example.com>");
        builder.UseSetting("Resend:ApiBaseUrl", _resend.BaseUrl);

        builder.ConfigureLogging(logging => logging.ClearProviders().AddProvider(Logs));
        builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IPictureDownloadService, FakePictureDownloadService>()));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try
        {
            Directory.Delete(_dataFolder, recursive: true);
        }
        catch (IOException)
        {
            // Still in use, e.g. by a virus scanner. It is only a temporary folder.
        }
    }
}
