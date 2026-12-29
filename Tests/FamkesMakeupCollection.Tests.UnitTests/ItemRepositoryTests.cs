using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.EFC.Repositories;
using FamkesMakeupCollection.Infrastructure.Migrations;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Storing products and tools one by one, on a migrated SQLite database.</summary>
public sealed class ItemRepositoryTests : IDisposable
{
    private static readonly DateTime AddedAt = new(2026, 12, 23, 22, 30, 15, DateTimeKind.Utc);

    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-item-repositories-").FullName;
    private readonly DbContextOptions<MakeupCollectionDbContext> _options;

    public ItemRepositoryTests()
    {
        var connectionString = $"Data Source={Path.Combine(_folder, "makeup.db")}";
        DatabaseMigrator.MigrateUp(connectionString, DatabaseProvider.Sqlite);
        _options = new DbContextOptionsBuilder<MakeupCollectionDbContext>().UseSqlite(connectionString).Options;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task Everything_about_a_product_is_stored()
    {
        var labels = await StoreLabelsAsync("Vegan", "SPF 15");
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: "Lipstick", line: "Velvet", colourFamilyKey: MakeupCollection.New(Owner).ColourFamilies[0].Key,
                shade: "04 Rosewood", finishKey: MakeupCollection.New(Owner).Finishes[0].Key, edition: "Holiday 2026", size: "3.5 g", labelKeys: labels,
                barcode: "3614273955539", quantity: 2, status: CollectionStatus.Owned, usageStatus: UsageStatus.InUse,
                openedOn: new DateOnly(2026, 11, 1), periodAfterOpeningMonths: 18, expiresOn: new DateOnly(2028, 1, 31),
                purchaseDate: new DateOnly(2026, 10, 30), retailPrice: 59.99m, purchasePrice: 49.99m, purchaseOrigin: PurchaseOrigin.Secondhand, notes: "Swapped.",
                thumbnailUrl: "https://example.com/lipstick.jpg", addedAt: AddedAt)
            .AddPicture("image/jpeg").AddPicture("image/png");

        await StoresAsync(c => new ProductRepository(c), product.SelectThumbnail(product.Pictures.All[1].Key));
    }

    [Fact]
    public async Task Everything_about_a_tool_is_stored()
    {
        var tool = Tool.Create(Owner, "Nail lamp", ToolType.Device, brand: "Rose Atelier", model: "F40", colour: "Rose gold", quantity: 3,
                condition: ItemCondition.Worn, status: CollectionStatus.Owned, purchaseDate: new DateOnly(2018, 1, 2),
                retailPrice: 30m, purchasePrice: 25m, purchaseOrigin: PurchaseOrigin.Gift, notes: "One flickers.", thumbnailUrl: "https://example.com/lamp.jpg",
                addedAt: AddedAt)
            .AddPicture("image/jpeg").AddPicture("image/png");

        await StoresAsync(c => new ToolRepository(c), tool.SelectThumbnail(tool.Pictures.All[1].Key));
    }

    [Fact]
    public async Task What_is_not_known_about_an_item_stays_unknown()
    {
        await StoresAsync(c => new ProductRepository(c), Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips));
        await StoresAsync(c => new ToolRepository(c), Tool.Create(Owner, "Angled blush brush"));
    }

    [Fact]
    public async Task A_changed_item_replaces_the_stored_one()
    {
        var labels = await StoreLabelsAsync("Vegan", "Refillable");
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, shade: "04 Rosewood", finishKey: MakeupCollection.New(Owner).Finishes[0].Key,
            labelKeys: [labels[0]], usageStatus: UsageStatus.InUse, openedOn: new DateOnly(2026, 11, 1), periodAfterOpeningMonths: 18, purchasePrice: 15m);
        await SaveAsync(c => new ProductRepository(c), product);

        var changed = product.Update("Rose Blush", "Other Brand", ProductCategory.Cheeks, labelKeys: labels, quantity: 3);
        await StoresAsync(c => new ProductRepository(c), changed);

        await using var dbContext = new MakeupCollectionDbContext(_options);
        (await dbContext.Products.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task When_an_item_was_added_stays_the_same_when_it_is_saved_again()
    {
        var known = SomeProduct("Known") with { AddedAt = AddedAt };
        var unknown = SomeProduct("Unknown");
        foreach (var product in new[] { known, unknown })
        {
            await SaveAsync(c => new ProductRepository(c), product);
            await SaveAsync(c => new ProductRepository(c), product with { Name = "Changed", AddedAt = AddedAt.AddDays(1) });
        }

        var stored = (await LoadAsync(c => new ProductRepository(c), known.Key))!;
        stored.Name.Should().Be("Changed");
        stored.AddedAt.Should().Be(AddedAt).And.BeIn(DateTimeKind.Utc);
        (await LoadAsync(c => new ProductRepository(c), unknown.Key))!.AddedAt.Should().BeNull();
    }

    [Fact]
    public async Task Items_of_one_owner_go_in_one_collection_however_their_account_id_is_written()
    {
        await SaveAsync(c => new ProductRepository(c), SomeProduct() with { CollectionKey = Owner.ToLowerInvariant() });
        await SaveAsync(c => new ToolRepository(c), SomeTool() with { CollectionKey = Owner.ToUpperInvariant() });
        await SaveAsync(c => new ToolRepository(c), SomeTool() with { CollectionKey = "somebody.else@example.com" });

        await using var dbContext = new MakeupCollectionDbContext(_options);
        (await dbContext.MakeupCollections.Select(c => c.Owner).ToListAsync())
            .Should().BeEquivalentTo(Owner.ToUpperInvariant(), "SOMEBODY.ELSE@EXAMPLE.COM");
    }

    [Fact]
    public async Task Deleting_a_product_takes_its_pictures_along_but_nothing_else()
    {
        var kept = SomeProduct("Kept").AddPicture("image/jpeg");
        var deleted = SomeProduct("Deleted").AddPicture("image/jpeg").AddPicture("image/png");
        await SaveAsync(c => new ProductRepository(c), kept);
        await SaveAsync(c => new ProductRepository(c), deleted);

        await using (var dbContext = new MakeupCollectionDbContext(_options))
        {
            await new ProductRepository(dbContext).DeleteAsync(deleted);
            // It is already gone.
            await new ProductRepository(dbContext).DeleteAsync(deleted);
        }

        (await LoadAsync(c => new ProductRepository(c), deleted.Key)).Should().BeNull();
        (await LoadAsync(c => new ProductRepository(c), kept.Key))!.Pictures.Should().BeEquivalentTo(kept.Pictures);
        await using var stored = new MakeupCollectionDbContext(_options);
        (await stored.ProductPictures.CountAsync()).Should().Be(1);
        (await stored.MakeupCollections.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_product_only_gets_labels_that_are_in_its_collection()
    {
        var own = (await StoreLabelsAsync("Vegan")).Single();
        var other = MakeupCollection.New("somebody.else@example.com").AddLabel("Refillable");
        await SaveCollectionAsync(other);

        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labelKeys: [other.Labels[0].Key, own, Guid.NewGuid()]);
        await SaveAsync(c => new ProductRepository(c), product);

        (await LoadAsync(c => new ProductRepository(c), product.Key))!.LabelKeys.Should().Equal(own);
    }

    [Fact]
    public async Task A_product_only_gets_a_finish_that_is_in_its_collection()
    {
        var other = MakeupCollection.New("somebody.else@example.com");
        await SaveCollectionAsync(other);

        foreach (var finish in new[] { other.Finishes[0].Key, Guid.NewGuid() })
        {
            var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, finishKey: finish);
            await SaveAsync(c => new ProductRepository(c), product);

            (await LoadAsync(c => new ProductRepository(c), product.Key))!.FinishKey.Should().BeNull();
        }
    }

    [Fact]
    public async Task A_product_only_gets_a_colour_family_that_is_in_its_collection()
    {
        var other = MakeupCollection.New("somebody.else@example.com");
        await SaveCollectionAsync(other);

        foreach (var colourFamily in new[] { other.ColourFamilies[0].Key, Guid.NewGuid() })
        {
            var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, colourFamilyKey: colourFamily);
            await SaveAsync(c => new ProductRepository(c), product);

            (await LoadAsync(c => new ProductRepository(c), product.Key))!.ColourFamilyKey.Should().BeNull();
        }
    }

    /// <summary>Adds labels to the owner's collection, and returns their keys.</summary>
    private async Task<IReadOnlyList<Guid>> StoreLabelsAsync(params string[] names)
    {
        var collection = names.Aggregate(MakeupCollection.New(Owner), (current, name) => current.AddLabel(name));
        await SaveCollectionAsync(collection);
        return collection.Labels.Select(l => l.Key).ToList();
    }

    private async Task SaveCollectionAsync(MakeupCollection collection)
    {
        await using var dbContext = new MakeupCollectionDbContext(_options);
        await new MakeupCollectionRepository(dbContext).SaveAsync(collection);
    }

    /// <summary>Saves an item, then a changed version of it without its pictures, and loads it again both times.</summary>
    private async Task StoresAsync<TItem>(Func<MakeupCollectionDbContext, IRepository<TItem, Guid>> repository, TItem item)
        where TItem : CollectionItem
    {
        await SaveAsync(repository, item);

        // The owner's account id is stored in upper case.
        var expected = item with { CollectionKey = Owner.ToUpperInvariant() };
        (await LoadAsync(repository, item.Key)).Should().BeEquivalentTo(expected, options => options.ComparingRecordsByMembers().WithStrictOrdering());

        var withoutPictures = item.DeletePictures(item.Pictures.All.Select(p => p.Key).ToList());
        await SaveAsync(repository, withoutPictures);

        (await LoadAsync(repository, item.Key))!.Pictures.All.Should().BeEmpty();
    }

    private async Task SaveAsync<TItem>(Func<MakeupCollectionDbContext, IRepository<TItem, Guid>> repository, TItem item) where TItem : CollectionItem
    {
        await using var dbContext = new MakeupCollectionDbContext(_options);
        await repository(dbContext).SaveAsync(item);
    }

    private async Task<TItem?> LoadAsync<TItem>(Func<MakeupCollectionDbContext, IRepository<TItem, Guid>> repository, Guid key) where TItem : CollectionItem
    {
        await using var dbContext = new MakeupCollectionDbContext(_options);
        return await repository(dbContext).GetAsync(key);
    }
}
