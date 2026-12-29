using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Account;
using FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;
using FamkesMakeupCollection.Presentation.Contracts.Collection;
using FamkesMakeupCollection.Presentation.Contracts.Finishes;
using FamkesMakeupCollection.Presentation.Contracts.Invites;
using FamkesMakeupCollection.Presentation.Contracts.Labels;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Tools;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

/// <summary>
/// An account for one test, with an empty collection. Its methods call the app's API, to quickly set up what a test
/// starts from and to check what was stored.
/// </summary>
public sealed class TestUser : IDisposable
{
    public const string Password = "correct horse battery";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IServiceProvider _services;
    private readonly string _id;
    private readonly HttpClient _http;

    private TestUser(IServiceProvider services, AppUser account, Cookie loginCookie)
    {
        _services = services;
        _id = account.Id;
        Name = $"{account.FirstName} {account.LastName}";
        Email = account.Email!;
        LoginCookie = loginCookie;
        _http = new HttpClient { BaseAddress = new Uri(loginCookie.Url!) };
        _http.DefaultRequestHeaders.Add("Cookie", $"{loginCookie.Name}={loginCookie.Value}");
    }

    public string Name { get; }
    public string Email { get; }

    /// <summary>Signs a browser in without going through the sign-in page.</summary>
    public Cookie LoginCookie { get; }

    public static async Task<TestUser> CreateAsync(AppServer app, string firstName, bool isAdmin)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        // A last name of its own keeps users apart in lists that show everybody.
        var id = Guid.NewGuid().ToString("N")[..12];
        var email = $"{firstName.ToLowerInvariant()}.{id}@example.com";
        var account = new AppUser { UserName = email, Email = email, FirstName = firstName, LastName = id, CreatedAt = DateTime.UtcNow };
        EnsureSucceeded(await users.CreateAsync(account, Password));
        if (isAdmin)
            EnsureSucceeded(await users.AddToRoleAsync(account, AccountRoles.Admin));

        return new TestUser(app.Services, account, await CreateLoginCookieAsync(scope.ServiceProvider, account, app.BaseUrl));
    }

    // ---- Setting up a collection ----

    public Task AddAsync(AddProductRequest product, params IEnumerable<byte[]> pictures) => PostItemAsync("api/products", product, pictures);

    public Task AddAsync(AddToolRequest tool, params IEnumerable<byte[]> pictures) => PostItemAsync("api/tools", tool, pictures);

    /// <summary>Adds labels to the user's own collection.</summary>
    /// <returns>Their keys, in the same order.</returns>
    /// <summary>The key of a colour family in the user's own collection, which starts with the common ones.</summary>
    public async Task<Guid> GetColourFamilyKeyAsync(string name) =>
        (await GetAsync<IReadOnlyList<GetMyColourFamiliesResponse>>("api/colour-families")).Single(family => family.Name == name).Key;

    public async Task<IReadOnlyList<Guid>> AddLabelsAsync(params string[] names)
    {
        foreach (var name in names)
            await SendAsync(HttpMethod.Post, "api/labels", JsonContent.Create(new AddLabelRequest { Name = name }, options: JsonOptions));

        var labels = await GetLabelsAsync();
        return names.Select(name => labels.Single(label => label.Name == name).Key).ToList();
    }

    /// <summary>Adds a finish to the user's own collection.</summary>
    public Task AddFinishAsync(string name) =>
        SendAsync(HttpMethod.Post, "api/finishes", JsonContent.Create(new AddFinishRequest { Name = name }, options: JsonOptions));

    /// <summary>The key of a finish in the user's own collection, which starts with the common ones.</summary>
    public async Task<Guid> GetFinishKeyAsync(string name) => (await GetFinishesAsync()).Single(finish => finish.Name == name).Key;

    /// <summary>
    /// Pretends that an item was added at another moment (in UTC), or before the app kept track of that. In the database,
    /// because nobody can change it in the app.
    /// </summary>
    public async Task SetAddedAtAsync(string name, DateTime? addedAt)
    {
        await using var scope = _services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MakeupCollectionDbContext>();
        var owner = _id.ToUpperInvariant();

        var changed = await database.Products.Where(p => p.MakeupCollection.Owner == owner && p.Name == name)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.AddedAt, addedAt));
        changed += await database.Tools.Where(t => t.MakeupCollection.Owner == owner && t.Name == name)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.AddedAt, addedAt));
        changed.Should().Be(1);
    }

    public Task ShareWithAsync(TestUser other, CollectionRole role) =>
        SendAsync(HttpMethod.Post, "api/collection/members",
            JsonContent.Create(new ShareCollectionRequest { Email = other.Email, Role = role }, options: JsonOptions));

    public Task ChangeRoleOfAsync(TestUser member, CollectionRole role) =>
        SendAsync(HttpMethod.Put, $"api/collection/members/{member._id}",
            JsonContent.Create(new ChangeMemberRoleRequest { Role = role }, options: JsonOptions));

    public Task StopSharingWithAsync(TestUser member) => SendAsync(HttpMethod.Delete, $"api/collection/members/{member._id}");

    public async Task DeleteProductAsync(string name) =>
        await SendAsync(HttpMethod.Delete, $"api/products/{(await GetProductAsync(name)).Key}");

    /// <summary>Turns capital letters in the names of items on.</summary>
    public Task CapitaliseNamesAsync() => SendAsync(HttpMethod.Put, "api/account/preferences",
        JsonContent.Create(new ChangePreferencesRequest { CapitaliseNames = true }, options: JsonOptions));

    // ---- Checking what is stored ----

    public async Task<GetMyProductsResponse> GetProductAsync(string name) => (await GetProductsAsync()).Single(p => p.Name == name);

    public Task<IReadOnlyList<GetMyProductsResponse>> GetProductsAsync() => GetAsync<IReadOnlyList<GetMyProductsResponse>>("api/products");

    public Task<IReadOnlyList<GetMyLabelsResponse>> GetLabelsAsync() => GetAsync<IReadOnlyList<GetMyLabelsResponse>>("api/labels");

    public Task<IReadOnlyList<GetMyFinishesResponse>> GetFinishesAsync() => GetAsync<IReadOnlyList<GetMyFinishesResponse>>("api/finishes");

    public async Task<GetMyToolsResponse> GetToolAsync(string name) =>
        (await GetAsync<IReadOnlyList<GetMyToolsResponse>>("api/tools")).Single(t => t.Name == name);

    /// <summary>The invite with this note. Only administrators can see invites.</summary>
    public async Task<GetInvitesResponse> GetInviteAsync(string note) =>
        (await GetAsync<IReadOnlyList<GetInvitesResponse>>("api/invites")).Single(i => i.Note == note);

    /// <summary>The key of this user's collection, as somebody it is shared with sees it.</summary>
    public async Task<string> GetCollectionKeyAsync() =>
        (await GetAsync<IReadOnlyList<GetMyCollectionsResponse>>("api/collections")).Single(c => c.Role == CollectionRole.Owner).Key;

    public void Dispose() => _http.Dispose();

    /// <summary>Sends an item and its pictures in one request, the way <see cref="ItemUpload"/> describes.</summary>
    private Task PostItemAsync<TItem>(string uri, TItem item, IEnumerable<byte[]> pictures)
    {
        var form = new MultipartFormDataContent { { JsonContent.Create(item, options: JsonOptions), ItemUpload.ItemPart } };
        foreach (var (index, picture) in pictures.Index())
        {
            var file = new ByteArrayContent(picture);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, ItemUpload.PicturesPart, $"picture-{index + 1}.png");
        }

        return SendAsync(HttpMethod.Post, uri, form);
    }

    private async Task<T> GetAsync<T>(string uri) => (await _http.GetFromJsonAsync<T>(uri, JsonOptions))!;

    private async Task SendAsync(HttpMethod method, string uri, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = content };
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"{method} {uri} replied {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task<Cookie> CreateLoginCookieAsync(IServiceProvider services, AppUser account, string baseUrl)
    {
        var options = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentityConstants.ApplicationScheme);
        var principal = await services.GetRequiredService<IUserClaimsPrincipalFactory<AppUser>>().CreateAsync(account);
        var properties = new AuthenticationProperties { IssuedUtc = DateTimeOffset.UtcNow, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1) };
        var ticket = new AuthenticationTicket(principal, properties, IdentityConstants.ApplicationScheme);

        return new Cookie { Name = options.Cookie.Name!, Value = options.TicketDataFormat.Protect(ticket), Url = baseUrl };
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
