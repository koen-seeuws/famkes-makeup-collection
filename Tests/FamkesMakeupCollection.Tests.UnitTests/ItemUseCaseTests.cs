using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Migrations;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Changing the items of a collection, through the dispatcher, on a migrated SQLite database. Items are found by their key
/// alone, so every command has to check whose they are.
/// </summary>
public sealed class ItemUseCaseTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-item-use-cases-").FullName;
    private readonly FakeUserContext _user = new();
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 23, 22, 30, 0, TimeSpan.Zero));
    private readonly ServiceProvider _services;

    public ItemUseCaseTests()
    {
        var connectionString = $"Data Source={Path.Combine(_folder, "makeup.db")}";
        DatabaseMigrator.MigrateUp(connectionString, DatabaseProvider.Sqlite);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUserContext>(_user);
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<IPictureStorageService, NoPictureStorage>();
        services.AddMakeupCollectionApplicationServices();
        services.AddSqlLitePersistenceServices(new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("ConnectionStrings:Database", connectionString)])
            .Build());
        _services = services.BuildServiceProvider();
    }

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public void Dispose()
    {
        _services.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>Every command that changes something that is already in a collection.</summary>
    public static TheoryData<string> Changes => new(Commands(new Items()).Keys);

    private static Dictionary<string, ICommand> Commands(Items items) => new ICommand[]
    {
        new UpdateProductCommand { Key = items.Product, Name = "Changed", Brand = "Changed", Category = ProductCategory.Other },
        new AcquireProductCommand { Key = items.Product, PurchaseDate = Today },
        new DeleteProductCommand { Key = items.Product },
        new UpdateToolCommand { Key = items.Tool, Name = "Changed" },
        new AcquireToolCommand { Key = items.Tool, PurchaseDate = Today },
        new DeleteToolCommand { Key = items.Tool }
    }.ToDictionary(command => command.GetType().Name);

    [Fact]
    public void Every_command_that_changes_an_item_is_tested()
    {
        var all = typeof(UpdateProductCommand).Assembly.GetTypes()
            .Where(t => typeof(ICommand).IsAssignableFrom(t) && t.GetProperty("Key")?.PropertyType == typeof(Guid));

        Commands(new Items()).Keys.Should().BeEquivalentTo(all.Select(t => t.Name));
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task The_owner_can_change_an_item(string change)
    {
        var items = await AddItemsAsync();
        var before = await CollectionAsync();

        await Dispatcher.SendAnyAsync(Commands(items)[change]);

        (await CollectionAsync()).Should().NotBeEquivalentTo(before);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task Somebody_else_cannot_change_an_item(string change)
    {
        var owner = _user.UserId;
        var items = await AddItemsAsync();
        var before = await CollectionAsync();

        _user.UserId = Guid.NewGuid().ToString();
        // They have a collection of their own.
        await AddItemsAsync();
        await this.Awaiting(t => t.Dispatcher.SendAnyAsync(Commands(items)[change])).Should().ThrowAsync<KeyNotFoundException>();

        _user.UserId = owner;
        (await CollectionAsync()).Should().BeEquivalentTo(before);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task An_item_that_does_not_exist_cannot_be_changed(string change)
    {
        await AddItemsAsync();
        var before = await CollectionAsync();

        await this.Awaiting(t => t.Dispatcher.SendAnyAsync(Commands(new Items())[change])).Should().ThrowAsync<KeyNotFoundException>();

        (await CollectionAsync()).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Changing_an_item_leaves_the_others_alone()
    {
        await Dispatcher.SendAsync(new AddToolCommand { Name = "Fan brush" });
        await Dispatcher.SendAsync(new AddToolCommand { Name = "Powder puff" });
        await Dispatcher.SendAsync(new AddToolCommand { Name = "Lash curler" });
        var tools = await Dispatcher.QueryAsync(new GetMyToolsQuery());
        tools.Select(t => t.Name).Should().Equal("Fan brush", "Powder puff", "Lash curler");

        await Dispatcher.SendAsync(new UpdateToolCommand { Key = tools[0].Key, Name = "Angled brush" });
        await Dispatcher.SendAsync(new DeleteToolCommand { Key = tools[1].Key });
        await Dispatcher.SendAsync(new AddToolCommand { Name = "Blending sponge" });

        (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Select(t => t.Name)
            .Should().Equal(["Angled brush", "Lash curler", "Blending sponge"], "they stay in the order they were added");
    }

    [Fact]
    public async Task Products_are_in_the_order_they_were_added()
    {
        foreach (var (brand, name) in new[] { ("Rose Atelier", "Velvet Lipstick"), ("Bloom", "Volume mascara"), ("Rose Atelier", "Rose Blush"), ("Bloom", "Day cream") })
            await Dispatcher.SendAsync(new AddProductCommand { Name = name, Brand = brand, Category = ProductCategory.Other });

        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Select(p => p.Name)
            .Should().Equal("Velvet Lipstick", "Volume mascara", "Rose Blush", "Day cream");
    }

    [Fact]
    public async Task When_an_item_was_added_never_changes()
    {
        var added = _time.GetUtcNow().UtcDateTime;
        var items = await AddItemsAsync();
        (await AddedAtAsync()).Should().Equal(added, added);

        var commands = Commands(items);
        foreach (var change in new[] { "AcquireProduct", "UpdateProduct", "AcquireTool", "UpdateTool" })
        {
            _time.Advance(TimeSpan.FromDays(1));
            await Dispatcher.SendAsync(commands[$"{change}Command"]);
        }

        (await AddedAtAsync()).Should().Equal(added, added);
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().AddedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    /// <summary>When the current user's product and tool were added.</summary>
    private async Task<IReadOnlyList<DateTime?>> AddedAtAsync() =>
    [
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().AddedAt,
        (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Single().AddedAt
    ];

    [Fact]
    public async Task A_product_tells_everything_about_it()
    {
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Vegan" });
        var vegan = (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Single().Key;
        var matte = (await Dispatcher.QueryAsync(new GetMyFinishesQuery())).Single(f => f.Name == "Matte").Key;
        var red = (await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery())).Single(f => f.Name == "Red").Key;
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick", Line = "Velvet", ColourFamilyKey = red, Shade = "04 Rosewood",
            FinishKey = matte, Edition = "Holiday 2026", Size = "3.5 g", LabelKeys = [vegan], Barcode = "3 614273 955539", Quantity = 2,
            UsageStatus = UsageStatus.InUse, OpenedOn = new DateOnly(2026, 11, 1), PeriodAfterOpeningMonths = 18, ExpiresOn = new DateOnly(2028, 1, 31),
            PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.",
            ThumbnailUrl = "https://example.com/lipstick.png"
        });

        var product = (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single();

        product.Should().BeEquivalentTo(new GetMyProductsQueryReply
        {
            Key = product.Key, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick", Line = "Velvet",
            ColourFamily = new() { Key = red, Name = "Red" },
            Shade = "04 Rosewood", Finish = new() { Key = matte, Name = "Matte" }, Edition = "Holiday 2026", Size = "3.5 g", Labels = [new() { Key = vegan, Name = "Vegan" }],
            Barcode = "3614273955539",
            Quantity = 2, Status = CollectionStatus.Owned, UsageStatus = UsageStatus.InUse, OpenedOn = new DateOnly(2026, 11, 1),
            PeriodAfterOpeningMonths = 18, ExpiresOn = new DateOnly(2028, 1, 31), UseBy = new DateOnly(2028, 1, 31),
            PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.",
            ThumbnailUrl = "https://example.com/lipstick.png", AddedAt = _time.GetUtcNow().UtcDateTime
        });
    }

    [Fact]
    public async Task Changing_and_acquiring_a_product_stores_what_was_filled_in()
    {
        var items = await AddItemsAsync();

        await Dispatcher.SendAsync(new UpdateProductCommand
        {
            Key = items.Product, Name = "Rose Blush", Brand = "Bloom", Category = ProductCategory.Cheeks, Status = CollectionStatus.Wishlist, Shade = "Peony"
        });
        await Dispatcher.SendAsync(new AcquireProductCommand
        {
            Key = items.Product, PurchaseDate = Today, PurchasePrice = 12.5m, PurchaseOrigin = PurchaseOrigin.New
        });

        var product = (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single();
        (product.Name, product.Brand, product.Category, product.Shade).Should().Be(("Rose Blush", "Bloom", ProductCategory.Cheeks, "Peony"));
        (product.Status, product.PurchaseDate, product.PurchasePrice, product.PurchaseOrigin)
            .Should().Be((CollectionStatus.Owned, Today, 12.5m, PurchaseOrigin.New));
    }

    [Fact]
    public async Task A_change_to_a_label_shows_on_the_products_that_have_it()
    {
        foreach (var name in new[] { "vegan", "Holy grail", "Refillable" })
            await Dispatcher.SendAsync(new AddLabelCommand { Name = name });
        var labels = await Dispatcher.QueryAsync(new GetMyLabelsQuery());
        labels.Select(l => l.Name).Should().Equal("Holy grail", "Refillable", "vegan");
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, LabelKeys = [labels[2].Key, labels[0].Key]
        });
        (await LabelsAsync()).Should().Equal(("Holy grail", 1), ("Refillable", 0), ("vegan", 1));

        await Dispatcher.SendAsync(new RenameLabelCommand { LabelKey = labels[2].Key, Name = "Cruelty-free" });
        (await LabelsOfProductAsync()).Should().Equal("Cruelty-free", "Holy grail");

        await Dispatcher.SendAsync(new DeleteLabelCommand { LabelKey = labels[0].Key });
        (await LabelsOfProductAsync()).Should().Equal("Cruelty-free");
        (await LabelsAsync()).Should().Equal(("Cruelty-free", 1), ("Refillable", 0));

        async Task<IEnumerable<(string, int)>> LabelsAsync() => (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Select(l => (l.Name, l.ProductCount));
        async Task<IEnumerable<string>> LabelsOfProductAsync() => (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Labels.Select(l => l.Name);
    }

    [Fact]
    public async Task Somebody_can_choose_a_finish_before_anything_is_in_their_collection()
    {
        var before = await Dispatcher.QueryAsync(new GetMyFinishesQuery());
        before.Select(f => f.Name).Should().BeEquivalentTo(Core.Domain.CollectionFinish.StarterNames).And.BeInAscendingOrder(StringComparer.CurrentCultureIgnoreCase);

        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, FinishKey = before[0].Key
        });

        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Finish!.Name.Should().Be(before[0].Name);
        (await Dispatcher.QueryAsync(new GetMyFinishesQuery())).Should().Equal([before[0] with { ProductCount = 1 }, .. before.Skip(1)]);
    }

    [Fact]
    public async Task A_change_to_a_finish_shows_on_the_products_that_have_it()
    {
        await Dispatcher.SendAsync(new AddFinishCommand { Name = "Blurred" });
        var blurred = (await Dispatcher.QueryAsync(new GetMyFinishesQuery())).Single(f => f.Name == "Blurred").Key;
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, FinishKey = blurred
        });

        await Dispatcher.SendAsync(new RenameFinishCommand { FinishKey = blurred, Name = "Soft focus" });
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Finish!.Name.Should().Be("Soft focus");

        await Dispatcher.SendAsync(new DeleteFinishCommand { FinishKey = blurred });
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Finish.Should().BeNull("the product itself stays");
    }

    [Fact]
    public async Task Finishes_that_are_all_deleted_stay_away()
    {
        foreach (var finish in await Dispatcher.QueryAsync(new GetMyFinishesQuery()))
            await Dispatcher.SendAsync(new DeleteFinishCommand { FinishKey = finish.Key });

        (await Dispatcher.QueryAsync(new GetMyFinishesQuery())).Should().BeEmpty();
    }

    [Fact]
    public async Task Somebody_can_choose_a_colour_family_before_anything_is_in_their_collection()
    {
        var before = await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery());
        before.Select(f => f.Name).Should().BeEquivalentTo(Core.Domain.ColourFamily.StarterNames).And.BeInAscendingOrder(StringComparer.CurrentCultureIgnoreCase);

        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, ColourFamilyKey = before[0].Key
        });

        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().ColourFamily!.Name.Should().Be(before[0].Name);
        (await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery())).Should().Equal([before[0] with { ProductCount = 1 }, .. before.Skip(1)]);
    }

    [Fact]
    public async Task A_change_to_a_colour_family_shows_on_the_products_that_have_it()
    {
        await Dispatcher.SendAsync(new AddColourFamilyCommand { Name = "Lilac" });
        var lilac = (await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery())).Single(f => f.Name == "Lilac").Key;
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, ColourFamilyKey = lilac
        });

        await Dispatcher.SendAsync(new RenameColourFamilyCommand { ColourFamilyKey = lilac, Name = "Lavender" });
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().ColourFamily!.Name.Should().Be("Lavender");

        await Dispatcher.SendAsync(new DeleteColourFamilyCommand { ColourFamilyKey = lilac });
        (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().ColourFamily.Should().BeNull("the product itself stays");
    }

    [Fact]
    public async Task Colour_families_that_are_all_deleted_stay_away()
    {
        foreach (var colourFamily in await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery()))
            await Dispatcher.SendAsync(new DeleteColourFamilyCommand { ColourFamilyKey = colourFamily.Key });

        (await Dispatcher.QueryAsync(new GetMyColourFamiliesQuery())).Should().BeEmpty();
    }

    [Fact]
    public async Task Everybody_has_labels_of_their_own()
    {
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Vegan" });
        await this.Awaiting(t => t.Dispatcher.SendAsync(new AddLabelCommand { Name = "vegan" })).Should().ThrowAsync<InvalidOperationException>();
        var label = (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Single();
        var owner = _user.UserId;

        _user.UserId = Guid.NewGuid().ToString();
        (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Should().BeEmpty();
        await Dispatcher.SendAsync(new AddLabelCommand { Name = "Vegan" });
        await this.Awaiting(t => t.Dispatcher.SendAsync(new RenameLabelCommand { LabelKey = label.Key, Name = "Changed" })).Should().ThrowAsync<KeyNotFoundException>();
        await this.Awaiting(t => t.Dispatcher.SendAsync(new DeleteLabelCommand { LabelKey = label.Key })).Should().ThrowAsync<KeyNotFoundException>();

        _user.UserId = owner;
        (await Dispatcher.QueryAsync(new GetMyLabelsQuery())).Should().Equal(label);
    }

    /// <summary>The keys of a user's items; ones that don't exist until they are added.</summary>
    private sealed record Items
    {
        public Guid Product { get; init; } = Guid.NewGuid();
        public Guid Tool { get; init; } = Guid.NewGuid();
    }

    /// <summary>Adds one of everything to the current user's wishlist.</summary>
    private async Task<Items> AddItemsAsync()
    {
        const CollectionStatus wishlist = CollectionStatus.Wishlist;
        await Dispatcher.SendAsync(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Status = wishlist
        });
        await Dispatcher.SendAsync(new AddToolCommand { Name = "Angled blush brush", Status = wishlist });

        return new Items
        {
            Product = (await Dispatcher.QueryAsync(new GetMyProductsQuery())).Single().Key,
            Tool = (await Dispatcher.QueryAsync(new GetMyToolsQuery())).Single().Key
        };
    }

    /// <summary>Everything in the current user's collection.</summary>
    private async Task<object> CollectionAsync() => new
    {
        Products = await Dispatcher.QueryAsync(new GetMyProductsQuery()),
        Tools = await Dispatcher.QueryAsync(new GetMyToolsQuery())
    };

    private sealed class FakeUserContext : IUserContext
    {
        public string UserId { get; set; } = Guid.NewGuid().ToString();
        public bool IsAdmin => false;
    }
}
