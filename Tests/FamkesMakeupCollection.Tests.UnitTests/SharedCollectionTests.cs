using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeMemberRole;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.LeaveCollection;
using FamkesMakeupCollection.Application.Abstractions.Commands.ShareCollection;
using FamkesMakeupCollection.Application.Abstractions.Commands.StopSharingCollection;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Infrastructure.Migrations;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Alice shares her collection with a viewer and an editor, but not with a stranger. Through the dispatcher, on a
/// migrated SQLite database with accounts.
/// </summary>
public sealed class SharedCollectionTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-shared-collection-").FullName;
    private readonly FakeUserContext _user = new();
    private readonly ServiceProvider _services;

    private string _alice = default!;
    private string _viewer = default!;
    private string _editor = default!;
    private string _stranger = default!;

    /// <summary>What is in Alice's collection.</summary>
    private Items _items = default!;

    public SharedCollectionTests()
    {
        var connectionString = $"Data Source={Path.Combine(_folder, "makeup.db")}";
        DatabaseMigrator.MigrateUp(connectionString, DatabaseProvider.Sqlite);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUserContext>(_user);
        services.AddSingleton<IPictureStorageService, OnePictureStorage>();
        services.AddMakeupCollectionApplicationServices();
        services.AddSqlLitePersistenceServices(new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("ConnectionStrings:Database", connectionString)])
            .Build());
        services.AddAccountServices(options => options.UseSqlite(connectionString));
        _services = services.BuildServiceProvider();
    }

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public async Task InitializeAsync()
    {
        _alice = await CreateAccountAsync("Alice", "Archer");
        _viewer = await CreateAccountAsync("Victor", "Viewer");
        _editor = await CreateAccountAsync("Edith", "Editor");
        _stranger = await CreateAccountAsync("Sam", "Stranger");

        _user.UserId = _alice;
        _items = await AddItemsAsync();
        await ShareAsync("victor@example.com", CollectionRole.Viewer);
        await ShareAsync("edith@example.com", CollectionRole.Editor);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    // ---- Changing items ----

    /// <summary>Every command that changes something in a collection, also one that adds to it.</summary>
    public static TheoryData<string> Changes => new(Commands(new Items(), "").Keys);

    private static Dictionary<string, ICommand> Commands(Items items, string collectionKey) => new ICommand[]
    {
        new AddProductCommand { CollectionKey = collectionKey, Name = "Added", Brand = "Added", Category = ProductCategory.Other },
        new UpdateProductCommand { Key = items.Product, Name = "Changed", Brand = "Changed", Category = ProductCategory.Other },
        new AcquireProductCommand { Key = items.Product, PurchaseDate = Today },
        new DeleteProductCommand { Key = items.Product },
        new AddToolCommand { CollectionKey = collectionKey, Name = "Added" },
        new UpdateToolCommand { Key = items.Tool, Name = "Changed" },
        new AcquireToolCommand { Key = items.Tool, PurchaseDate = Today },
        new DeleteToolCommand { Key = items.Tool }
    }.ToDictionary(command => command.GetType().Name);

    [Fact]
    public void Every_command_that_changes_items_is_tested()
    {
        var all = typeof(UpdateProductCommand).Assembly.GetTypes()
            .Where(t => typeof(ICommand).IsAssignableFrom(t)
                        && new[] { "Key", "CollectionKey" }.Any(name => t.GetProperty(name) is not null))
            .Except([typeof(LeaveCollectionCommand)]);

        Commands(new Items(), "").Keys.Should().BeEquivalentTo(all.Select(t => t.Name));
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task An_editor_can_change_the_collection(string change)
    {
        var before = await CollectionAsync();

        _user.UserId = _editor;
        await Dispatcher.SendAnyAsync(Commands(_items, _alice)[change]);

        (await CollectionAsync()).Should().NotBeEquivalentTo(before);
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Should().BeEmpty("nothing ends up in the editor's own collection");
        (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_viewer_cannot_change_the_collection(string change)
    {
        var before = await CollectionAsync();

        _user.UserId = _viewer;
        await this.Awaiting(t => t.Dispatcher.SendAnyAsync(Commands(_items, _alice)[change])).Should()
            .ThrowAsync<UnauthorizedAccessException>().WithMessage("You can look at this collection, but not change it.");

        (await CollectionAsync()).Should().BeEquivalentTo(before);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_stranger_cannot_change_the_collection(string change)
    {
        var before = await CollectionAsync();

        _user.UserId = _stranger;
        await this.Awaiting(t => t.Dispatcher.SendAnyAsync(Commands(_items, _alice)[change])).Should().ThrowAsync<KeyNotFoundException>();

        (await CollectionAsync()).Should().BeEquivalentTo(before);
    }

    // ---- Looking at items ----

    [Fact]
    public void Every_query_about_a_collection_is_tested()
    {
        typeof(GetMyProductsQuery).Assembly.GetTypes().Where(t => t.GetProperty("CollectionKey") is not null && t.Name.EndsWith("Query"))
            .Should().BeEquivalentTo([typeof(GetMyProductsQuery), typeof(GetMyToolsQuery), typeof(GetMyColourFamiliesQuery), typeof(GetMyLabelsQuery), typeof(GetMyFinishesQuery), typeof(GetMyCollectionSummaryQuery)]);
    }

    [Fact]
    public async Task The_owner_sees_prices_and_notes_and_so_does_an_editor()
    {
        await BuyEverythingAsync();
        var owner = await SeenByAsync(_alice);
        var editor = await SeenByAsync(_editor);

        owner.Prices.Should().Equal(12m, 10m, 22m, 20m);
        owner.Notes.Should().Equal("Product note", "Tool note");
        owner.TotalSpent.Should().Be(30m);
        editor.Should().BeEquivalentTo(owner);
    }

    [Fact]
    public async Task A_viewer_sees_the_items_without_prices_and_notes()
    {
        await BuyEverythingAsync();
        var owner = await SeenByAsync(_alice);
        var viewer = await SeenByAsync(_viewer);

        viewer.Names.Should().Equal("Velvet Lipstick", "Angled blush brush");
        viewer.Prices.Should().Equal([null, null, null, null]);
        viewer.Notes.Should().Equal([null, null]);
        viewer.TotalSpent.Should().BeNull();
        viewer.OwnedProducts.Should().Be(owner.OwnedProducts).And.Be(1);
    }

    [Fact]
    public async Task A_stranger_sees_nothing_and_cannot_tell_whether_there_is_a_collection()
    {
        _user.UserId = _stranger;

        foreach (var key in new[] { _alice, Guid.NewGuid().ToString() })
        {
            var refusals = new List<string>();
            foreach (var query in new Func<Task>[]
                     {
                         () => Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = key }),
                         () => Dispatcher.QueryAsync(new GetMyToolsQuery { CollectionKey = key }),
                         () => Dispatcher.QueryAsync(new GetMyColourFamiliesQuery { CollectionKey = key }),
                         () => Dispatcher.QueryAsync(new GetMyLabelsQuery { CollectionKey = key }),
                         () => Dispatcher.QueryAsync(new GetMyFinishesQuery { CollectionKey = key }),
                         () => Dispatcher.QueryAsync(new GetMyCollectionSummaryQuery { CollectionKey = key }),
                         () => Dispatcher.SendAsync(new AddProductCommand { CollectionKey = key, Name = "Added", Brand = "Added", Category = ProductCategory.Other })
                     })
                refusals.Add((await query.Should().ThrowAsync<KeyNotFoundException>()).Which.Message);

            refusals.Should().AllBe("This collection is not shared with you (any more).");
        }

        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Should().BeEmpty();
    }

    [Theory]
    [InlineData(CollectionItemType.Product)]
    [InlineData(CollectionItemType.Tool)]
    public async Task Pictures_are_only_shown_to_who_the_collection_is_shared_with(CollectionItemType itemType)
    {
        var (item, picture) = itemType switch
        {
            CollectionItemType.Product => (_items.Product, (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().PictureKeys.Single()),
            _ => (_items.Tool, (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Single().PictureKeys.Single())
        };

        async Task<bool> IsShownToAsync(string userId)
        {
            _user.UserId = userId;
            return await Dispatcher.QueryAsync(new GetMyPictureQuery { ItemType = itemType, ItemKey = item, PictureKey = picture }) is not null;
        }

        (await IsShownToAsync(_alice)).Should().BeTrue();
        (await IsShownToAsync(_viewer)).Should().BeTrue();
        (await IsShownToAsync(_editor)).Should().BeTrue();
        (await IsShownToAsync(_stranger)).Should().BeFalse();
    }

    // ---- Labels ----

    [Fact]
    public async Task An_editor_uses_the_labels_of_the_owner()
    {
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Vegan" });
        _user.UserId = _editor;
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Holy grail" });
        var own = (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Single();
        var alices = (await Dispatcher.QueryAsync(new GetMyLabelsQuery { CollectionKey = _alice })).Single();
        alices.Name.Should().Be("Vegan");

        await Dispatcher.SendAsync(new UpdateProductCommand
        {
            Key = _items.Product, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, LabelKeys = [own.Key, alices.Key]
        });

        _user.UserId = _viewer;
        (await Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _alice })).Single().Labels.Select(l => l.Name).Should().Equal("Vegan");
        (await Dispatcher.QueryAsync(new GetMyLabelsQuery { CollectionKey = _alice })).Should().ContainSingle(l => l.ProductCount == 1);
    }

    [Fact]
    public async Task Only_the_owner_can_change_the_labels()
    {
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Vegan" });
        var label = (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Single();

        _user.UserId = _editor;
        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteLabelCommand { LabelKey = label.Key })).Should().ThrowAsync<KeyNotFoundException>();

        _user.UserId = _alice;
        (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Should().Equal(label);
    }

    [Fact]
    public async Task An_editor_uses_the_finishes_of_the_owner_and_cannot_change_them()
    {
        var alices = await Dispatcher.QueryAsync(new GetMyFinishesQuery());
        _user.UserId = _editor;
        var own = await Dispatcher.QueryAsync(new GetMyFinishesQuery());
        (await Dispatcher.QueryAsync(new GetMyFinishesQuery { CollectionKey = _alice })).Should().Equal(alices);

        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteFinishCommand { FinishKey = alices[0].Key })).Should().ThrowAsync<KeyNotFoundException>();
        (await FinishAfterChoosingAsync(alices[0].Key)).Should().Be(alices[0].Name);
        (await FinishAfterChoosingAsync(own[0].Key)).Should().BeNull();

        async Task<string?> FinishAfterChoosingAsync(Guid finish)
        {
            await Dispatcher.SendAsync(new UpdateProductCommand
            {
                Key = _items.Product, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, FinishKey = finish
            });
            return (await Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _alice })).Single().Finish?.Name;
        }
    }

    [Fact]
    public async Task An_editor_uses_the_colour_families_of_the_owner_and_cannot_change_them()
    {
        var alices = await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery());
        _user.UserId = _editor;
        var own = await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery());
        (await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery { CollectionKey = _alice })).Should().Equal(alices);

        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteColourFamilyCommand { ColourFamilyKey = alices[0].Key })).Should().ThrowAsync<KeyNotFoundException>();
        (await ColourFamilyAfterChoosingAsync(alices[0].Key)).Should().Be(alices[0].Name);
        (await ColourFamilyAfterChoosingAsync(own[0].Key)).Should().BeNull();

        async Task<string?> ColourFamilyAfterChoosingAsync(Guid colourFamily)
        {
            await Dispatcher.SendAsync(new UpdateProductCommand
            {
                Key = _items.Product, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, ColourFamilyKey = colourFamily
            });
            return (await Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _alice })).Single().ColourFamily?.Name;
        }
    }

    // ---- Sharing ----

    [Fact]
    public async Task The_owner_sees_who_it_is_shared_with()
    {
        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Select(m => (m.UserId.ToLowerInvariant(), m.Name, m.Email, m.Role)).Should().Equal(
            (_viewer, "Victor Viewer", "victor@example.com", CollectionRole.Viewer),
            (_editor, "Edith Editor", "edith@example.com", CollectionRole.Editor));

        // Members don't see each other: this is about their own collection.
        _user.UserId = _editor;
        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Should().BeEmpty();
    }

    [Fact]
    public async Task Everybody_sees_the_collections_they_can_open()
    {
        _user.UserId = _editor;
        await ShareAsync("victor@example.com", CollectionRole.Editor);

        (await CollectionsOfAsync(_viewer)).Should().Equal(
            (_viewer, "Victor Viewer", CollectionRole.Owner),
            (_alice, "Alice Archer", CollectionRole.Viewer),
            (_editor, "Edith Editor", CollectionRole.Editor));
        (await CollectionsOfAsync(_stranger)).Should().Equal((_stranger, "Sam Stranger", CollectionRole.Owner));
    }

    [Theory]
    [InlineData("nobody@example.com", "Nobody has an account with this email address. An administrator can invite them first.")]
    [InlineData("VICTOR@example.com", "The collection is already shared with them.")]
    [InlineData("alice@example.com", "This is your own collection.")]
    public async Task Sharing_is_refused_with_a_reason(string email, string reason)
    {
        await this.Awaiting(t => t.ShareAsync(email, CollectionRole.Editor)).Should()
            .ThrowAsync<InvalidOperationException>().WithMessage(reason);

        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Select(m => m.Role)
            .Should().Equal(CollectionRole.Viewer, CollectionRole.Editor);
    }

    [Theory]
    [InlineData("sam@example.com", CollectionRole.Owner)]
    [InlineData("sam", CollectionRole.Viewer)]
    [InlineData("", CollectionRole.Viewer)]
    public async Task Invalid_sharing_is_refused(string email, CollectionRole role)
    {
        await this.Awaiting(t => t.ShareAsync(email, role)).Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task A_viewer_can_become_an_editor_and_the_other_way_around()
    {
        await Dispatcher.SendAsync(new ChangeMemberRoleCommand { UserId = _viewer, Role = CollectionRole.Editor });
        await Dispatcher.SendAsync(new ChangeMemberRoleCommand { UserId = _editor, Role = CollectionRole.Viewer });

        _user.UserId = _viewer;
        await Dispatcher.SendAsync(new DeleteProductCommand { Key = _items.Product });
        _user.UserId = _editor;
        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteToolCommand { Key = _items.Tool }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task It_can_be_shared_no_longer()
    {
        await Dispatcher.SendAsync(new StopSharingCollectionCommand { UserId = _editor });

        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Should().ContainSingle(m => m.Name == "Victor Viewer");
        await AssertHasNoAccessAsync(_editor);
    }

    [Fact]
    public async Task Somebody_can_leave_a_collection()
    {
        _user.UserId = _viewer;
        await Dispatcher.SendAsync(new LeaveCollectionCommand { CollectionKey = _alice });

        await AssertHasNoAccessAsync(_viewer);
        _user.UserId = _alice;
        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Should().ContainSingle(m => m.Name == "Edith Editor");
    }

    [Fact]
    public async Task Nobody_can_change_who_somebody_elses_collection_is_shared_with()
    {
        // These are always about their own collection, which isn't shared.
        _user.UserId = _editor;
        await this.Awaiting(t => t.Dispatcher.SendAsync(new ChangeMemberRoleCommand { UserId = _viewer, Role = CollectionRole.Editor }))
            .Should().ThrowAsync<KeyNotFoundException>();
        await this.Awaiting(t => t.Dispatcher.SendAsync(new StopSharingCollectionCommand { UserId = _viewer })).Should().ThrowAsync<KeyNotFoundException>();

        _user.UserId = _stranger;
        // The same answer for somebody else's collection as for one that doesn't exist, without the account ids in it.
        foreach (var collection in new[] { _alice, Guid.NewGuid().ToString(), _stranger })
            await this.Awaiting(t => t.Dispatcher.SendAsync(new LeaveCollectionCommand { CollectionKey = collection })).Should()
                .ThrowAsync<KeyNotFoundException>().WithMessage("This collection is not shared with you (any more).");

        _user.UserId = _alice;
        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Select(m => m.Role).Should().Equal(CollectionRole.Viewer, CollectionRole.Editor);
    }

    [Fact]
    public async Task An_empty_collection_can_be_shared()
    {
        _user.UserId = _stranger;
        await ShareAsync("victor@example.com", CollectionRole.Viewer);

        _user.UserId = _viewer;
        (await Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _stranger })).Should().BeEmpty();
    }

    [Fact]
    public async Task Somebody_whose_account_is_gone_can_still_be_removed()
    {
        await using (var scope = _services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            (await users.DeleteAsync((await users.FindByIdAsync(_viewer))!)).Succeeded.Should().BeTrue();
        }

        var member = (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).First();
        member.Name.Should().BeNull();
        member.Email.Should().BeNull();
        await Dispatcher.SendAsync(new StopSharingCollectionCommand { UserId = member.UserId });

        (await Dispatcher.QueryAsync(new GetCollectionMembersQuery())).Should().ContainSingle(m => m.Name == "Edith Editor");
    }

    // ---- Changing the same thing ----

    [Fact]
    public async Task Of_two_changes_to_the_same_item_the_last_one_is_kept()
    {
        _user.UserId = _editor;
        await Dispatcher.SendAsync(new UpdateProductCommand
        {
            Key = _items.Product, Name = "Changed", Brand = "Rose Atelier", Category = ProductCategory.Lips
        });

        _user.UserId = _alice;
        await Dispatcher.SendAsync(new UpdateProductCommand
        {
            Key = _items.Product, Name = "Changed too", Brand = "Rose Atelier", Category = ProductCategory.Lips
        });

        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Name.Should().Be("Changed too");
    }

    // ---- Helpers ----

    /// <summary>The keys of a user's items; ones that don't exist until they are added.</summary>
    private sealed record Items
    {
        public Guid Product { get; init; } = Guid.NewGuid();
        public Guid Tool { get; init; } = Guid.NewGuid();
    }

    /// <summary>What somebody sees of Alice's collection; prices and notes in the order of the names.</summary>
    private sealed record Seen(IReadOnlyList<string> Names, IReadOnlyList<decimal?> Prices, IReadOnlyList<string?> Notes, decimal? TotalSpent, int OwnedProducts);

    /// <summary>Gives everything in Alice's collection a price: what is only wished for has none.</summary>
    private async Task BuyEverythingAsync()
    {
        await Dispatcher.SendAsync(new AcquireProductCommand { Key = _items.Product, PurchaseDate = Today, PurchasePrice = 10 });
        await Dispatcher.SendAsync(new AcquireToolCommand { Key = _items.Tool, PurchaseDate = Today, PurchasePrice = 20 });
    }

    private async Task<Seen> SeenByAsync(string userId)
    {
        _user.UserId = userId;
        var product = (await Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _alice })).Single();
        var tool = (await Dispatcher.QueryAsync(new GetMyToolsQuery { CollectionKey = _alice.ToUpperInvariant() })).Single();
        var summary = await Dispatcher.QueryAsync(new GetMyCollectionSummaryQuery { CollectionKey = _alice });

        return new Seen(
            [product.Name, tool.Name],
            [product.RetailPrice, product.PurchasePrice, tool.RetailPrice, tool.PurchasePrice],
            [product.Notes, tool.Notes],
            summary.TotalSpent,
            summary.OwnedProducts);
    }

    private async Task AssertHasNoAccessAsync(string userId)
    {
        _user.UserId = userId;
        (await Dispatcher.QueryAsync(new GetMyCollectionsQuery())).Should().ContainSingle(c => c.Role == CollectionRole.Owner);
        await this.Awaiting(t => t.Dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = _alice })).Should().ThrowAsync<KeyNotFoundException>();
        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteProductCommand { Key = _items.Product })).Should().ThrowAsync<KeyNotFoundException>();
    }

    private async Task<IEnumerable<(string, string, CollectionRole)>> CollectionsOfAsync(string userId)
    {
        _user.UserId = userId;
        return (await Dispatcher.QueryAsync(new GetMyCollectionsQuery())).Select(c => (c.Key, c.OwnerName, c.Role));
    }

    private Task ShareAsync(string email, CollectionRole role) =>
        Dispatcher.SendAsync(new ShareCollectionCommand { Email = email, Role = role });

    private async Task<string> CreateAccountAsync(string firstName, string lastName)
    {
        await using var scope = _services.CreateAsyncScope();
        var email = $"{firstName.ToLowerInvariant()}@example.com";
        var user = new AppUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().CreateAsync(user)).Succeeded.Should().BeTrue();
        return user.Id;
    }

    /// <summary>Adds one of everything to the current user's wishlist, with a picture and a note.</summary>
    private async Task<Items> AddItemsAsync()
    {
        const CollectionStatus wishlist = CollectionStatus.Wishlist;
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Status = wishlist, RetailPrice = 12, Notes = "Product note",
            Pictures = [PictureSamples.Jpeg]
        });
        await Dispatcher.SendAsync(new AddToolCommand
        {
            Name = "Angled blush brush", Status = wishlist, RetailPrice = 22, Notes = "Tool note", Pictures = [PictureSamples.Jpeg]
        });

        return new Items
        {
            Product = (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Key,
            Tool = (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Single().Key
        };
    }

    /// <summary>Everything in Alice's collection, as she sees it.</summary>
    private async Task<object> CollectionAsync()
    {
        var user = _user.UserId;
        _user.UserId = _alice;
        try
        {
            return new
            {
                Products = await Dispatcher.QueryAsync(new GetMyProductsQuery()),
                Tools = await Dispatcher.QueryAsync(new GetMyToolsQuery())
            };
        }
        finally
        {
            _user.UserId = user;
        }
    }

    private sealed class FakeUserContext : IUserContext
    {
        public string UserId { get; set; } = string.Empty;
        public bool IsAdmin => false;
    }

    /// <summary>Has the same picture everywhere.</summary>
    private sealed class OnePictureStorage : IPictureStorageService
    {
        public Task UploadAsync(PictureLocation location, Stream content, string contentType, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Stream?> DownloadAsync(PictureLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream?>(new MemoryStream(PictureSamples.Jpeg));

        public Task DeleteAsync(PictureLocation location, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteFolderAsync(PictureFolder folder, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
