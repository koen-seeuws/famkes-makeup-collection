using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.EFC.Repositories;
using FamkesMakeupCollection.Infrastructure.Migrations;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Two saves that overlap, e.g. from two tabs. Without a transaction around them, SQLite lets them interleave like
/// PostgreSQL does in production (read committed).
/// </summary>
public sealed class OverlappingSaveTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-overlapping-saves-").FullName;
    private readonly DbContextOptions<MakeupCollectionDbContext> _options;

    public OverlappingSaveTests()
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
    public async Task Pictures_that_two_tabs_add_to_a_product_are_both_kept()
    {
        var product = SomeProduct().AddPicture("image/jpeg");
        await SaveAsync(product);

        await using var firstTab = new MakeupCollectionDbContext(_options);
        await using var secondTab = new MakeupCollectionDbContext(_options);
        var first = (await new ProductRepository(firstTab).GetAsync(product.Key))!.AddPicture("image/png");
        var second = (await new ProductRepository(secondTab).GetAsync(product.Key))!.AddPicture("image/webp");

        await new ProductRepository(firstTab).SaveAsync(first);
        await new ProductRepository(secondTab).SaveAsync(second);

        (await LoadAsync(product.Key)).Pictures.All.Select(p => p.Key).Should()
            .BeEquivalentTo([product.Pictures.All[0].Key, first.Pictures.All[1].Key, second.Pictures.All[1].Key]);
    }

    [Fact]
    public async Task Of_two_tabs_that_change_a_product_the_last_one_is_kept()
    {
        var product = SomeProduct();
        await SaveAsync(product);

        await using var firstTab = new MakeupCollectionDbContext(_options);
        await using var secondTab = new MakeupCollectionDbContext(_options);
        var first = await new ProductRepository(firstTab).GetAsync(product.Key);
        var second = await new ProductRepository(secondTab).GetAsync(product.Key);

        await new ProductRepository(firstTab).SaveAsync(first! with { Shade = "04 Rosewood" });
        await new ProductRepository(secondTab).SaveAsync(second! with { Shade = "07 Peony" });

        (await LoadAsync(product.Key)).Shade.Should().Be("07 Peony");
    }

    [Fact]
    public async Task A_product_that_was_deleted_after_it_was_loaded_is_not_brought_back()
    {
        var product = SomeProduct();
        await SaveAsync(product);

        await using var firstTab = new MakeupCollectionDbContext(_options);
        await using var secondTab = new MakeupCollectionDbContext(_options);
        var first = await new ProductRepository(firstTab).GetAsync(product.Key);
        await new ProductRepository(secondTab).DeleteAsync(product);

        await new ProductRepository(firstTab).Awaiting(r => r.SaveAsync(first! with { Notes = "Lent to Ann." }))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("It was changed in the meantime. Try again.");

        await using var dbContext = new MakeupCollectionDbContext(_options);
        (await new ProductRepository(dbContext).GetAsync(product.Key)).Should().BeNull();
    }

    [Fact]
    public async Task Of_two_tabs_that_add_somebodys_first_product_at_once_one_is_asked_to_try_again()
    {
        await using var firstTab = new MakeupCollectionDbContext(_options);
        // Both create the collection the products are in; the second tab is first.
        firstTab.SavingChanges += (_, _) => SaveAsync(SomeProduct("Day cream")).GetAwaiter().GetResult();

        await new ProductRepository(firstTab).Awaiting(r => r.SaveAsync(SomeProduct()))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("It was changed in the meantime. Try again.");

        await using var dbContext = new MakeupCollectionDbContext(_options);
        (await dbContext.Products.Select(p => p.Name).ToListAsync()).Should().Equal("Day cream");
    }

    [Fact]
    public async Task A_product_that_was_not_loaded_first_replaces_what_is_stored()
    {
        var product = SomeProduct();
        await SaveAsync(product.AddPicture("image/jpeg"));

        await SaveAsync(product);

        (await LoadAsync(product.Key)).Pictures.All.Should().BeEmpty();
    }

    private async Task SaveAsync(Product product)
    {
        await using var dbContext = new MakeupCollectionDbContext(_options);
        await new ProductRepository(dbContext).SaveAsync(product);
    }

    private async Task<Product> LoadAsync(Guid key)
    {
        await using var dbContext = new MakeupCollectionDbContext(_options);
        return (await new ProductRepository(dbContext).GetAsync(key))!;
    }
}
