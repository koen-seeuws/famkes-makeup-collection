using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Migrations;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Saving items with their pictures, and showing those, through the dispatcher, on a migrated SQLite database.</summary>
public sealed class PictureUseCaseTests : IDisposable
{
    private const string WebPicture = "https://example.com/pictures/lipstick.jpg";

    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-picture-use-cases-").FullName;
    private readonly FakeUserContext _user = new() { UserId = Guid.NewGuid().ToString().ToUpperInvariant() };
    private readonly MemoryPictureStorage _storage = new();
    private readonly Database _database = new();
    private readonly RecordedLogs _logs = new();
    private readonly ServiceProvider _services;

    public PictureUseCaseTests()
    {
        var connectionString = $"Data Source={Path.Combine(_folder, "makeup.db")}";
        DatabaseMigrator.MigrateUp(connectionString, DatabaseProvider.Sqlite);

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_logs));
        services.AddSingleton<IUserContext>(_user);
        services.AddSingleton<IPictureStorageService>(_storage);
        services.AddMakeupCollectionApplicationServices();
        services.AddSqlLitePersistenceServices(new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("ConnectionStrings:Database", connectionString)])
            .Build());
        MakeUnreliable<Product>(services);
        MakeUnreliable<Tool>(services);
        _services = services.BuildServiceProvider();
    }

    private void MakeUnreliable<TItem>(IServiceCollection services) where TItem : CollectionItem
    {
        var repository = services.Single(s => s.ServiceType == typeof(IRepository<TItem, Guid>)).ImplementationType!;
        services.AddScoped<IRepository<TItem, Guid>>(provider => new UnreliableRepository<TItem>(
            (IRepository<TItem, Guid>)ActivatorUtilities.CreateInstance(provider, repository), _database));
    }

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public static TheoryData<CollectionItemType> ItemTypes => new(Enum.GetValues<CollectionItemType>());

    public void Dispose()
    {
        _services.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_new_item_is_saved_with_its_pictures(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Png], thumbnail: 1);

        var pictures = await PicturesAsync(itemType);
        pictures!.Keys.Should().HaveCount(2);
        pictures.ThumbnailKey.Should().Be(pictures.Keys[1]);
        pictures.ThumbnailUrl.Should().Be(WebPicture, "it can be chosen again later");
        (await ShowAsync(itemType, item, pictures.Keys[0])).Should().BeEquivalentTo(("image/jpeg", PictureSamples.Jpeg));
        (await ShowAsync(itemType, item, pictures.Keys[1])).Should().BeEquivalentTo(("image/png", PictureSamples.Png));
        _storage.Pictures.Keys.Should().BeEquivalentTo(pictures.Keys.Select(key => new PictureLocation(_user.UserId, itemType, item, key)));
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Pictures_are_added_deleted_and_chosen_by_saving_the_item(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Jpeg]);
        var (first, second) = await KeysAsync(itemType);

        await SaveAsync(itemType, item, new PictureChanges { Thumbnail = new() { PictureKey = first } });
        (await PicturesAsync(itemType)).Should().BeEquivalentTo(new Pictures(WebPicture, [first, second], first));

        // Without a choice, the thumbnail stays.
        await SaveAsync(itemType, item, PictureChanges.None);
        (await PicturesAsync(itemType)).Should().BeEquivalentTo(new Pictures(WebPicture, [first, second], first));

        await SaveAsync(itemType, item, Add(PictureSamples.Png) with { Deleted = [first], Thumbnail = new() { AddedIndex = 0 } });
        var (kept, added) = await KeysAsync(itemType);
        kept.Should().Be(second);
        (await PicturesAsync(itemType))!.ThumbnailKey.Should().Be(added);
        (await ShowAsync(itemType, item, first)).Should().BeNull();
        (await ShowAsync(itemType, item, added)).Should().BeEquivalentTo(("image/png", PictureSamples.Png));
        _storage.Pictures.Keys.Select(l => l.PictureKey).Should().BeEquivalentTo([second, added]);

        await SaveAsync(itemType, item, new PictureChanges { Thumbnail = new() });
        (await PicturesAsync(itemType)).Should().BeEquivalentTo(new Pictures(WebPicture, [second, added], null));
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Deleting_an_item_deletes_its_pictures(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Png]);

        await DeleteItemAsync(itemType, item);

        _storage.Pictures.Should().BeEmpty();
        (await PicturesAsync(itemType)).Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Deleting_an_item_deletes_images_left_behind_in_its_folder_but_no_others(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg]);
        var leftBehind = new PictureLocation(_user.UserId, itemType, item, Guid.NewGuid());
        var ofAnotherItem = leftBehind with { ItemKey = Guid.NewGuid() };
        var ofSomebodyElse = leftBehind with { CollectionId = Guid.NewGuid().ToString() };
        foreach (var location in new[] { leftBehind, ofAnotherItem, ofSomebodyElse })
            _storage.Pictures[location] = PictureSamples.Png;

        await DeleteItemAsync(itemType, item);

        _storage.Pictures.Keys.Should().BeEquivalentTo([ofAnotherItem, ofSomebodyElse]);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Saving_an_item_without_its_thumbnail_url_keeps_the_own_pictures(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg], thumbnail: 0);
        var picture = (await PicturesAsync(itemType))!.Keys.Single();

        await SaveAsync(itemType, item, PictureChanges.None, thumbnailUrl: null);

        (await PicturesAsync(itemType)).Should().BeEquivalentTo(new Pictures(null, [picture], picture));
        (await ShowAsync(itemType, item, picture)).Should().NotBeNull();
    }

    [Fact]
    public async Task Somebody_else_cannot_see_or_change_a_picture()
    {
        var product = await AddItemAsync(CollectionItemType.Product, [PictureSamples.Jpeg]);
        var picture = (await PicturesAsync(CollectionItemType.Product))!.Keys.Single();

        _user.UserId = Guid.NewGuid().ToString().ToUpperInvariant();
        var other = await AddItemAsync(CollectionItemType.Product);

        (await ShowAsync(CollectionItemType.Product, product, picture)).Should().BeNull();
        await this.Awaiting(t => t.SaveAsync(CollectionItemType.Product, product, new PictureChanges { Deleted = [picture] }))
            .Should().ThrowAsync<KeyNotFoundException>();
        await this.Awaiting(t => t.SaveAsync(CollectionItemType.Product, other, new PictureChanges { Thumbnail = new() { PictureKey = picture } }))
            .Should().ThrowAsync<InvalidOperationException>();
        // Not a picture of their own product, so there is nothing to delete.
        await SaveAsync(CollectionItemType.Product, other, new PictureChanges { Deleted = [picture] });
        _storage.Pictures.Should().ContainSingle();
    }

    [Fact]
    public async Task A_picture_is_only_found_with_its_own_item()
    {
        await AddItemAsync(CollectionItemType.Product, [PictureSamples.Jpeg]);
        var tool = await AddItemAsync(CollectionItemType.Tool);
        var picture = (await PicturesAsync(CollectionItemType.Product))!.Keys.Single();

        (await ShowAsync(CollectionItemType.Tool, tool, picture)).Should().BeNull();
        (await ShowAsync(CollectionItemType.Product, Guid.NewGuid(), picture)).Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_picture_that_is_already_gone_can_be_deleted_but_not_chosen(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg]);
        var before = _storage.Pictures.Keys.ToList();
        var gone = Guid.NewGuid();

        await SaveAsync(itemType, item, new PictureChanges { Deleted = [gone] });
        await this.Awaiting(t => t.SaveAsync(itemType, item, Add(PictureSamples.Png) with { Thumbnail = new() { PictureKey = gone } }))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*thumbnail was deleted*");

        _storage.Pictures.Keys.Should().Equal(before);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task An_item_with_the_most_pictures_it_can_have_can_have_one_replaced_but_not_one_more(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [.. Enumerable.Repeat(PictureSamples.Jpeg, CollectionItemLimits.MaxPictures)]);
        var first = (await PicturesAsync(itemType))!.Keys[0];

        await SaveAsync(itemType, item, Add(PictureSamples.Png) with { Deleted = [first] });
        await this.Awaiting(t => t.SaveAsync(itemType, item, Add(PictureSamples.Png))).Should().ThrowAsync<InvalidOperationException>();

        _storage.Pictures.Should().HaveCount(CollectionItemLimits.MaxPictures);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_file_that_is_not_a_picture_is_refused_by_the_validator(CollectionItemType itemType)
    {
        // The handlers rely on it: they don't check it again.
        var file = "<html>"u8.ToArray();

        await this.Awaiting(t => t.AddItemAsync(itemType, [PictureSamples.Jpeg, file])).Should().ThrowAsync<CommandValidationException>();
        (await PicturesAsync(itemType)).Should().BeNull("there is no item");
        _storage.Pictures.Should().BeEmpty();

        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg]);
        var before = await PicturesAsync(itemType);

        await this.Awaiting(t => t.SaveAsync(itemType, item, Add(PictureSamples.Png, file))).Should().ThrowAsync<CommandValidationException>();
        (await PicturesAsync(itemType)).Should().BeEquivalentTo(before);
        _storage.Pictures.Should().ContainSingle();
    }

    // ---- All of it is saved, or nothing. Every handler does this itself, so each of them is tested. ----

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_new_item_is_not_saved_when_one_of_its_pictures_cannot_be(CollectionItemType itemType)
    {
        _storage.FailingUpload = 2;

        await this.Awaiting(t => t.AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Png]))
            .Should().ThrowAsync<PictureStorageUnavailableException>();

        (await PicturesAsync(itemType)).Should().BeNull("there is no item");
        _storage.Pictures.Should().BeEmpty("the first one is cleaned up");
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Nothing_about_an_item_changes_when_a_picture_cannot_be_added(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg], thumbnail: 0);
        _storage.FailingUpload = 3;

        await NothingChangesAsync<PictureStorageUnavailableException>(itemType, item);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Nothing_about_an_item_changes_when_a_picture_cannot_be_deleted(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg], thumbnail: 0);
        _storage.Undeletable = (await PicturesAsync(itemType))!.Keys.Single();

        await NothingChangesAsync<PictureStorageUnavailableException>(itemType, item);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task New_images_are_cleaned_up_when_the_item_cannot_be_saved(CollectionItemType itemType)
    {
        _database.IsFull = true;
        await this.Awaiting(t => t.AddItemAsync(itemType, [PictureSamples.Jpeg])).Should().ThrowAsync<TimeoutException>();
        _storage.Pictures.Should().BeEmpty();

        _database.IsFull = false;
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg], thumbnail: 0);
        _database.IsFull = true;
        await NothingChangesAsync<TimeoutException>(itemType, item);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task Images_that_cannot_be_cleaned_up_are_logged(CollectionItemType itemType)
    {
        _database.IsFull = true;
        _storage.CanDelete = false;

        // Still what went wrong first.
        await this.Awaiting(t => t.AddItemAsync(itemType, [PictureSamples.Jpeg])).Should().ThrowAsync<TimeoutException>();

        var leftBehind = _storage.Pictures.Keys.Should().ContainSingle().Subject;
        _logs.Entries.Should().ContainSingle(e => e.Level == LogLevel.Warning)
            .Which.Message.Should().Contain($"{itemType} {leftBehind.ItemKey}").And.Contain(leftBehind.PictureKey.ToString());
    }

    [Fact]
    public async Task An_image_that_is_missing_from_the_storage_is_logged()
    {
        var product = await AddItemAsync(CollectionItemType.Product, [PictureSamples.Jpeg]);
        var picture = (await PicturesAsync(CollectionItemType.Product))!.Keys.Single();
        _storage.Pictures.Clear();

        (await ShowAsync(CollectionItemType.Product, product, picture)).Should().BeNull();

        _logs.Entries.Should().ContainSingle(e => e.Level == LogLevel.Warning).Which.Message.Should().Contain(picture.ToString());
    }

    /// <summary>Tries to replace an item's only picture by two others, and to change something about the item itself.</summary>
    private async Task NothingChangesAsync<TException>(CollectionItemType itemType, Guid item) where TException : Exception
    {
        var before = await PicturesAsync(itemType);

        await this.Awaiting(t => t.SaveAsync(itemType, item,
            Add(PictureSamples.Png, PictureSamples.Png) with { Deleted = before!.Keys }, thumbnailUrl: null)).Should().ThrowAsync<TException>();

        (await PicturesAsync(itemType)).Should().BeEquivalentTo(before, "the thumbnail URL isn't changed either");
        _storage.Pictures.Keys.Select(l => l.PictureKey).Should().Equal(before!.Keys);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task An_item_is_not_deleted_when_its_pictures_cannot_be(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg]);
        var before = await PicturesAsync(itemType);
        _storage.Undeletable = before!.Keys.Single();

        await this.Awaiting(t => t.DeleteItemAsync(itemType, item)).Should().ThrowAsync<PictureStorageUnavailableException>();

        (await PicturesAsync(itemType)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_browser_that_goes_away_once_images_are_being_deleted_does_not_stop_the_save(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Png]);
        using var browser = new CancellationTokenSource();
        _storage.Deleting = browser.Cancel;

        await SaveAsync(itemType, item, new PictureChanges { Deleted = (await PicturesAsync(itemType))!.Keys }, cancellationToken: browser.Token);

        (await PicturesAsync(itemType))!.Keys.Should().BeEmpty();
        _storage.Pictures.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(ItemTypes))]
    public async Task A_browser_that_goes_away_once_images_are_being_deleted_does_not_stop_the_delete(CollectionItemType itemType)
    {
        var item = await AddItemAsync(itemType, [PictureSamples.Jpeg, PictureSamples.Png]);
        using var browser = new CancellationTokenSource();
        _storage.Deleting = browser.Cancel;

        await DeleteItemAsync(itemType, item, browser.Token);

        (await PicturesAsync(itemType)).Should().BeNull();
        _storage.Pictures.Should().BeEmpty();
    }

    // ---- Every kind of item, seen the same way ----

    private sealed record Pictures(string? ThumbnailUrl, IReadOnlyList<Guid> Keys, Guid? ThumbnailKey);

    private static PictureChanges Add(params byte[][] pictures) => new() { Added = pictures };

    /// <summary>Adds the only item of its kind, with a thumbnail from another website.</summary>
    /// <returns>The item's key.</returns>
    private async Task<Guid> AddItemAsync(CollectionItemType itemType, byte[][]? pictures = null, int? thumbnail = null)
    {
        pictures ??= [];
        await Dispatcher.SendAnyAsync(itemType switch
        {
            CollectionItemType.Product => new AddProductCommand
            {
                Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, ThumbnailUrl = WebPicture, Pictures = pictures,
                ThumbnailPictureIndex = thumbnail
            },
            _ => (ICommand)new AddToolCommand
            {
                Name = "Angled blush brush", ThumbnailUrl = WebPicture, Pictures = pictures, ThumbnailPictureIndex = thumbnail
            }
        });

        return itemType switch
        {
            CollectionItemType.Product => (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Key,
            _ => (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Single().Key
        };
    }

    /// <summary>Saves an item without changing anything but its pictures and thumbnail URL.</summary>
    private Task SaveAsync(CollectionItemType itemType, Guid key, PictureChanges pictures, string? thumbnailUrl = WebPicture,
        CancellationToken cancellationToken = default) => Dispatcher.SendAsync(itemType switch
    {
        CollectionItemType.Product => new UpdateProductCommand
        {
            Key = key, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, ThumbnailUrl = thumbnailUrl, Pictures = pictures
        },
        _ => (ICommand)new UpdateToolCommand { Key = key, Name = "Angled blush brush", ThumbnailUrl = thumbnailUrl, Pictures = pictures }
    }, cancellationToken);

    private Task DeleteItemAsync(CollectionItemType itemType, Guid key, CancellationToken cancellationToken = default) => Dispatcher.SendAsync(itemType switch
    {
        CollectionItemType.Product => new DeleteProductCommand { Key = key },
        _ => (ICommand)new DeleteToolCommand { Key = key }
    }, cancellationToken);

    private async Task<Pictures?> PicturesAsync(CollectionItemType itemType) => itemType switch
    {
        CollectionItemType.Product => (await Dispatcher.QueryAsync(new GetMyProductsQuery()))
            .Select(p => new Pictures(p.ThumbnailUrl, p.PictureKeys, p.ThumbnailPictureKey)).SingleOrDefault(),
        _ => (await Dispatcher.QueryAsync(new GetMyToolsQuery()))
            .Select(t => new Pictures(t.ThumbnailUrl, t.PictureKeys, t.ThumbnailPictureKey)).SingleOrDefault()
    };

    /// <summary>The keys of the only two pictures of the only item of its kind.</summary>
    private async Task<(Guid First, Guid Second)> KeysAsync(CollectionItemType itemType)
    {
        var keys = (await PicturesAsync(itemType))!.Keys;
        keys.Should().HaveCount(2);
        return (keys[0], keys[1]);
    }

    private async Task<(string ContentType, byte[] Content)?> ShowAsync(CollectionItemType itemType, Guid item, Guid picture)
    {
        var reply = await Dispatcher.QueryAsync(new GetMyPictureQuery { ItemType = itemType, ItemKey = item, PictureKey = picture });
        if (reply is null)
            return null;

        using var content = new MemoryStream();
        await using (reply.Content)
            await reply.Content.CopyToAsync(content);
        return (reply.ContentType, content.ToArray());
    }

    private sealed class FakeUserContext : IUserContext
    {
        public required string UserId { get; set; }
        public bool IsAdmin => false;
    }

    /// <summary>Whether saving to the database fails.</summary>
    private sealed class Database
    {
        public bool IsFull { get; set; }
    }

    private sealed class UnreliableRepository<TItem>(IRepository<TItem, Guid> repository, Database database)
        : IRepository<TItem, Guid> where TItem : CollectionItem
    {
        public Task<TItem?> GetAsync(Guid key, CancellationToken ct = default) => repository.GetAsync(key, ct);

        public Task SaveAsync(TItem item, CancellationToken ct = default) =>
            database.IsFull ? throw new TimeoutException() : repository.SaveAsync(item, ct);

        public Task DeleteAsync(TItem item, CancellationToken ct = default) =>
            database.IsFull ? throw new TimeoutException() : repository.DeleteAsync(item, ct);
    }

    private sealed class MemoryPictureStorage : IPictureStorageService
    {
        private int _uploads;

        public Dictionary<PictureLocation, byte[]> Pictures { get; } = [];

        /// <summary>Which upload fails, counted from 1. Empty when none does.</summary>
        public int? FailingUpload { get; set; }

        /// <summary>The picture that can't be deleted. Empty when all can.</summary>
        public Guid? Undeletable { get; set; }

        /// <summary>Whether any picture can be deleted at all.</summary>
        public bool CanDelete { get; set; } = true;

        /// <summary>Called right before a picture or folder is deleted.</summary>
        public Action? Deleting { get; set; }

        public async Task UploadAsync(PictureLocation location, Stream content, string contentType, CancellationToken cancellationToken = default)
        {
            if (++_uploads == FailingUpload)
                throw new PictureStorageUnavailableException("The storage is unavailable.");

            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, cancellationToken);
            Pictures[location] = copy.ToArray();
        }

        public Task<Stream?> DownloadAsync(PictureLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream?>(Pictures.TryGetValue(location, out var content) ? new MemoryStream(content) : null);

        public Task DeleteAsync(PictureLocation location, CancellationToken cancellationToken = default)
        {
            Deleting?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            if (!CanDelete || location.PictureKey == Undeletable)
                throw new PictureStorageUnavailableException("The storage is unavailable.");

            Pictures.Remove(location);
            return Task.CompletedTask;
        }

        public Task DeleteFolderAsync(PictureFolder folder, CancellationToken cancellationToken = default)
        {
            Deleting?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();

            var locations = Pictures.Keys.Where(l => l.Path.StartsWith($"{folder.Path}/")).ToList();
            if (!CanDelete || locations.Any(l => l.PictureKey == Undeletable))
                throw new PictureStorageUnavailableException("The storage is unavailable.");

            locations.ForEach(l => Pictures.Remove(l));
            return Task.CompletedTask;
        }
    }
}
