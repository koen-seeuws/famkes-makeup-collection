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
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: "Lipstick", line: "Velvet",
                shade: "04 Rosewood", finish: ProductFinish.Matte, edition: "Holiday 2026", size: "3.5 g", labels: ["Vegan", "SPF 15"],
                barcode: "3614273955539", quantity: 2, status: CollectionStatus.Owned, usageStatus: UsageStatus.InUse,
                openedOn: new DateOnly(2026, 11, 1), periodAfterOpeningMonths: 18, expiresOn: new DateOnly(2028, 1, 31),
                purchaseDate: new DateOnly(2026, 10, 30), purchasePrice: 49.99m, purchaseOrigin: PurchaseOrigin.Secondhand, notes: "Swapped.",
                thumbnailUrl: "https://example.com/lipstick.jpg")
            .AddPicture("image/jpeg").AddPicture("image/png");

        await StoresAsync(c => new ProductRepository(c), product.SelectThumbnail(product.Pictures.All[1].Key));
    }

    [Fact]
    public async Task Everything_about_a_tool_is_stored()
    {
        var tool = Tool.Create(Owner, "Nail lamp", ToolType.Device, brand: "Rose Atelier", model: "F40", colour: "Rose gold", quantity: 3,
                condition: ItemCondition.Worn, status: CollectionStatus.Owned, purchaseDate: new DateOnly(2018, 1, 2),
                purchasePrice: 25m, purchaseOrigin: PurchaseOrigin.Gift, notes: "One flickers.", thumbnailUrl: "https://example.com/lamp.jpg")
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
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, shade: "04 Rosewood", finish: ProductFinish.Matte,
            labels: ["Vegan"], usageStatus: UsageStatus.InUse, openedOn: new DateOnly(2026, 11, 1), periodAfterOpeningMonths: 18, purchasePrice: 15m);
        await SaveAsync(c => new ProductRepository(c), product);

        var changed = product.Update("Rose Blush", "Other Brand", ProductCategory.Cheeks, labels: ["Refillable", "Vegan"], quantity: 3);
        await StoresAsync(c => new ProductRepository(c), changed);

        await using var dbContext = new MakeupCollectionDbContext(_options);
        (await dbContext.Products.CountAsync()).Should().Be(1);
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
