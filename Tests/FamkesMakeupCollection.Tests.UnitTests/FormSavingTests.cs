using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Saving an item's form: its fields and what was changed about its pictures go to the server in one request. When that
/// fails it can be tried again, as the form stays open.
/// </summary>
public sealed class FormSavingTests : IDisposable
{
    private const string WebPicture = "https://example.com/pictures/lipstick.png";

    private static readonly Guid Item = Guid.NewGuid();

    private readonly FakeServer _server = new();
    private readonly ServiceProvider _services;

    public FormSavingTests()
    {
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(new HttpClient(_server) { BaseAddress = new Uri("http://localhost/") })
            .AddSingleton<NavigationManager, FakeNavigationManager>()
            .AddMudBlazorSnackbar()
            .AddApiServices()
            .BuildServiceProvider();
    }

    private IEnumerable<string?> Messages => _services.GetRequiredService<ISnackbar>().ShownSnackbars.Select(s => s.Message);

    // ---- A new item ----

    [Fact]
    public void Until_the_item_is_saved_its_pictures_are_shown_from_the_form()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);

        Choose(pictures, "front");
        pictures.ThumbnailKey = Choose(pictures, "back");

        pictures.IsNew.Should().BeTrue();
        pictures.All.Select(p => p.Url).Should().Equal("blob:front", "blob:back");
        pictures.ThumbnailUrl.Should().Be("blob:back");
    }

    [Fact]
    public async Task A_new_item_is_sent_with_its_pictures_in_order_and_the_chosen_thumbnail()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        Choose(pictures, "front");
        pictures.ThumbnailKey = Choose(pictures, "back");
        Choose(pictures, "side");

        (await SaveAsync(pictures)).Should().Be(SaveResult.Saved);

        _server.Requests.Should().Equal("POST /api/products");
        _server.Name.Should().Be("Velvet Lipstick");
        _server.Added.Should().Equal("front", "back", "side");
        _server.ThumbnailPictureIndex.Should().Be(1);
        Messages.Should().Equal("'Velvet Lipstick' added.");
    }

    /// <summary>The page shows the item by its key.</summary>
    [Fact]
    public async Task A_new_item_gets_its_key_once_it_is_saved()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);

        await SaveAsync(pictures);

        pictures.ItemKey.Should().Be(_server.NewKey);
    }

    [Fact]
    public async Task Without_a_choice_the_thumbnail_is_left_alone()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        Choose(pictures, "front");

        await SaveAsync(pictures);

        _server.Added.Should().Equal("front");
        _server.ThumbnailPictureIndex.Should().BeNull();
    }

    [Fact]
    public async Task Pictures_that_are_still_being_made_smaller_are_waited_for()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        var shrinking = new TaskCompletionSource();
        pictures.Adding = shrinking.Task;

        var saving = SaveAsync(pictures);
        Choose(pictures, "front");
        shrinking.SetResult();
        await saving;

        _server.Added.Should().Equal("front");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_tool_is_saved_the_same_way(bool isNew)
    {
        var pictures = isNew
            ? ItemPicturesModel.ForNew(CollectionItemType.Tool)
            : ItemPicturesModel.From(new GetMyToolsResponse { Key = Item, Name = "Angled blush brush" });
        pictures.ThumbnailKey = Choose(pictures, "front");

        var result = await _services.GetRequiredService<FormSavingService>().SaveAsync(new ToolFormModel { Name = "Angled blush brush" }, pictures);

        result.Should().Be(SaveResult.Saved);
        _server.Requests.Should().Equal(isNew ? "POST /api/tools" : $"PUT /api/tools/{Item}");
        pictures.ItemKey.Should().Be(isNew ? _server.NewKey : Item);
        _server.Name.Should().Be("Angled blush brush");
        _server.Added.Should().Equal("front");
        (isNew ? _server.ThumbnailPictureIndex : _server.Changes!.Thumbnail!.AddedIndex).Should().Be(0);
    }

    // ---- A saved item ----

    [Fact]
    public async Task Changing_nothing_about_a_saved_items_pictures_changes_nothing()
    {
        var key = Guid.NewGuid();

        (await SaveAsync(Saved([key], thumbnail: key))).Should().Be(SaveResult.Saved);

        _server.Requests.Should().Equal(UpdateItem);
        _server.Added.Should().BeEmpty();
        _server.Changes.Should().BeEquivalentTo(new PictureChangesRequest());
        Messages.Should().Equal("'Velvet Lipstick' updated.");
    }

    [Fact]
    public async Task Changes_to_a_saved_items_pictures_are_shown_in_the_form_and_only_sent_when_it_is_saved()
    {
        Guid front = Guid.NewGuid(), back = Guid.NewGuid();
        var pictures = Saved([front, back], thumbnail: front);

        pictures.Delete(front);
        pictures.ThumbnailKey = Choose(pictures, "side");

        pictures.All.Select(p => p.Url).Should().Equal(WebPicture, $"api/pictures/Product/{Item}/{back}", "blob:side");
        pictures.ThumbnailUrl.Should().Be("blob:side");
        _server.Requests.Should().BeEmpty();

        await SaveAsync(pictures);

        _server.Requests.Should().Equal(UpdateItem);
        _server.Added.Should().Equal("side");
        _server.Changes.Should().BeEquivalentTo(new PictureChangesRequest { Deleted = [front], Thumbnail = new() { AddedIndex = 0 } });
    }

    [Fact]
    public async Task Another_saved_picture_or_the_web_one_can_be_chosen_as_thumbnail()
    {
        Guid front = Guid.NewGuid(), back = Guid.NewGuid();

        var pictures = Saved([front, back], thumbnail: front);
        pictures.ThumbnailKey = back;
        await SaveAsync(pictures);
        _server.Changes!.Thumbnail.Should().Be(new PictureChangesRequest.ThumbnailRequest { PictureKey = back });

        pictures = Saved([front, back], thumbnail: back);
        pictures.ThumbnailKey = null;
        await SaveAsync(pictures);
        _server.Changes!.Thumbnail.Should().Be(new PictureChangesRequest.ThumbnailRequest());
    }

    [Fact]
    public async Task A_thumbnail_chosen_and_changed_back_is_no_change()
    {
        Guid front = Guid.NewGuid(), back = Guid.NewGuid();
        var pictures = Saved([front, back], thumbnail: front);

        pictures.ThumbnailKey = back;
        pictures.ThumbnailKey = front;
        await SaveAsync(pictures);

        _server.Changes!.Thumbnail.Should().BeNull();
    }

    [Fact]
    public async Task A_new_picture_that_was_deleted_again_is_not_sent()
    {
        var pictures = Saved([]);

        Choose(pictures, "front");
        pictures.ThumbnailKey = Choose(pictures, "back");
        pictures.Delete(pictures.ThumbnailKey.Value);
        pictures.ThumbnailUrl.Should().Be(WebPicture);
        await SaveAsync(pictures);

        _server.Added.Should().Equal("front");
        _server.Changes.Should().BeEquivalentTo(new PictureChangesRequest());
    }

    // ---- When it fails ----

    [Fact]
    public async Task Without_a_connection_nothing_is_saved_and_everything_can_be_tried_again()
    {
        _server.IsReachable = false;
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        pictures.ThumbnailKey = Choose(pictures, "front");

        (await SaveAsync(pictures)).Should().Be(SaveResult.Failed);

        Messages.Should().Equal("'Velvet Lipstick' is not saved: The server can't be reached. Check your connection and try again.");
        pictures.ThumbnailUrl.Should().Be("blob:front");

        _server.IsReachable = true;
        _server.Requests.Clear();
        (await SaveAsync(pictures)).Should().Be(SaveResult.Saved);

        _server.Requests.Should().Equal("POST /api/products");
        _server.Added.Should().Equal("front");
        // The message about the first try is gone.
        Messages.Should().Equal("'Velvet Lipstick' added.");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task What_the_server_refuses_can_be_tried_again(HttpStatusCode status)
    {
        _server.Refuse("products", status);
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        Choose(pictures, "front");

        (await SaveAsync(pictures)).Should().Be(SaveResult.Failed);

        pictures.IsNew.Should().BeTrue();
        pictures.All.Select(p => p.Url).Should().Equal("blob:front");
        Messages.Should().ContainSingle().Which.Should().StartWith("'Velvet Lipstick' is not saved:");
    }

    [Fact]
    public async Task Pictures_that_are_too_large_together_are_not_sent()
    {
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        for (var i = 0; i < 9; i++)
            pictures.Add(new NewPicture($"{i}", new byte[10 * 1024 * 1024], $"blob:{i}"));

        (await SaveAsync(pictures)).Should().Be(SaveResult.Failed);

        _server.Requests.Should().BeEmpty();
        Messages.Should().ContainSingle().Which.Should().Contain("too large together");
    }

    [Fact]
    public async Task An_item_that_was_deleted_meanwhile_cannot_be_saved()
    {
        _server.Refuse(Item.ToString(), HttpStatusCode.NotFound);
        var pictures = Saved([]);
        Choose(pictures, "front");

        (await SaveAsync(pictures)).Should().Be(SaveResult.Gone);

        _server.Requests.Should().Equal(UpdateItem);
        Messages.Should().Equal("'Velvet Lipstick' can't be saved: it no longer exists.");
    }

    // ---- Helpers ----

    private static readonly string UpdateItem = $"PUT /api/products/{Item}";

    private static Guid Choose(ItemPicturesModel pictures, string name) =>
        pictures.Add(new NewPicture(name, PictureSamples.Jpeg, $"blob:{name}"));

    /// <summary>The pictures of a saved product with a thumbnail from another website.</summary>
    private static ItemPicturesModel Saved(IReadOnlyList<Guid> keys, Guid? thumbnail = null) => ItemPicturesModel.From(new GetMyProductsResponse
    {
        Key = Item,
        Name = "Velvet Lipstick",
        Brand = "Rose Atelier",
        Category = ProductCategory.Lips,
        ThumbnailUrl = WebPicture,
        PictureKeys = keys,
        ThumbnailPictureKey = thumbnail
    });

    private Task<SaveResult> SaveAsync(ItemPicturesModel pictures) => _services.GetRequiredService<FormSavingService>()
        .SaveAsync(new ProductFormModel { Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips }, pictures);

    public void Dispose() => _services.Dispose();

    private sealed class FakeServer : HttpMessageHandler
    {
        private readonly Dictionary<string, HttpStatusCode> _replies = [];

        public List<string> Requests { get; } = [];
        public bool IsReachable { get; set; } = true;

        /// <summary>What the last item was sent with: its name, the names of its new pictures, and what else is about its pictures.</summary>
        public string? Name { get; private set; }
        public IReadOnlyList<string> Added { get; private set; } = [];
        public int? ThumbnailPictureIndex { get; private set; }
        public PictureChangesRequest? Changes { get; private set; }

        /// <summary>The key that new items get.</summary>
        public Guid NewKey { get; } = Guid.NewGuid();

        /// <summary>Sets the reply for a URL, by its last part.</summary>
        public void Refuse(string what, HttpStatusCode status) => _replies[what] = status;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            if (!IsReachable)
                throw new HttpRequestException("Failed to fetch");

            if (request.Content is MultipartFormDataContent form)
            {
                var item = await form.Single(part => NameOf(part) == ItemUpload.ItemPart).ReadFromJsonAsync<JsonElement>(cancellationToken);
                Name = item.TryGetProperty("name", out var name) ? name.GetString() : null;
                ThumbnailPictureIndex = item.TryGetProperty("thumbnailPictureIndex", out var index) ? index.Deserialize<int?>() : null;
                Changes = item.TryGetProperty("pictures", out var changes) ? changes.Deserialize<PictureChangesRequest>(JsonSerializerOptions.Web) : null;
                Added = form.Where(part => NameOf(part) == ItemUpload.PicturesPart)
                    .Select(part => part.Headers.ContentDisposition!.FileName!.Trim('"')).ToList();
            }

            if (_replies.TryGetValue(request.RequestUri.Segments[^1], out var refused))
                return new HttpResponseMessage(refused);

            return request.Method == HttpMethod.Post
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new AddItemResponse { Key = NewKey }) }
                : new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        private static string NameOf(HttpContent part) => part.Headers.ContentDisposition!.Name!.Trim('"');
    }

    private sealed class FakeNavigationManager : NavigationManager
    {
        public FakeNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }
}
