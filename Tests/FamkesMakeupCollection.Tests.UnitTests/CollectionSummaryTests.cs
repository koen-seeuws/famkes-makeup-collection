using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Migrations;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>The figures on the dashboard, on a migrated SQLite database and a clock that stands still.</summary>
public sealed class CollectionSummaryTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private readonly string _folder = Directory.CreateTempSubdirectory("famkes-summary-").FullName;
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeUserContext _user = new();
    private readonly string _connectionString;
    private ServiceProvider _services;

    public CollectionSummaryTests()
    {
        _connectionString = $"Data Source={Path.Combine(_folder, "makeup.db")}";
        DatabaseMigrator.MigrateUp(_connectionString, DatabaseProvider.Sqlite);
        _services = CreateServices(_time);
    }

    private ServiceProvider CreateServices(TimeProvider time)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(time);
        services.AddSingleton<IUserContext>(_user);
        services.AddSingleton<IPictureStorageService, NoPictureStorage>();
        services.AddMakeupCollectionApplicationServices();
        services.AddSqlLitePersistenceServices(new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("ConnectionStrings:Database", _connectionString)])
            .Build());
        return services.BuildServiceProvider();
    }

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public void Dispose()
    {
        _services.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task An_empty_collection_has_only_zeros()
    {
        var summary = await SummaryAsync();

        (summary.OwnedProducts, summary.WishlistProducts, summary.OwnedTools, summary.WishlistTools, summary.TotalSpent).Should().Be((0, 0, 0, 0, 0m));
        summary.Brands.Should().BeEmpty();
        summary.UseSoon.Should().BeEmpty();
        summary.OwnedProductsByCategory.Should().Equal(Enum.GetValues<ProductCategory>().ToDictionary(category => category, _ => 0));
        summary.OwnedProductsByUsageStatus.Should().Equal(Enum.GetValues<UsageStatus>().ToDictionary(status => status, _ => 0));
    }

    [Fact]
    public async Task What_is_owned_counts_every_copy_and_the_wishlist_every_wish()
    {
        await AddAsync(Product("Velvet Lipstick") with { Quantity = 3 });
        await AddAsync(Product("Rose Blush"));
        await AddAsync(Product("Day cream") with { Status = CollectionStatus.Wishlist, Quantity = 5 });
        await AddAsync(new AddToolCommand { Name = "Powder puff", Quantity = 4 });
        await AddAsync(new AddToolCommand { Name = "Lighted mirror", Quantity = 2, Status = CollectionStatus.Wishlist });
        await AddAsync(new AddToolCommand { Name = "Lash curler", Status = CollectionStatus.Wishlist });

        var summary = await SummaryAsync();

        (summary.OwnedProducts, summary.WishlistProducts, summary.OwnedTools, summary.WishlistTools).Should().Be((4, 1, 4, 2));
    }

    [Fact]
    public async Task The_total_spent_is_what_was_paid_for_what_is_owned()
    {
        // The price is of all copies together.
        await AddAsync(Product("Velvet Lipstick") with { PurchasePrice = 10.10m, Quantity = 2 });
        await AddAsync(Product("Rose Blush") with { PurchasePrice = null });
        await AddAsync(Product("Day cream") with { PurchasePrice = 100m, Status = CollectionStatus.Wishlist });
        await AddAsync(new AddToolCommand { Name = "Powder puff", PurchasePrice = 5.05m });
        await AddAsync(new AddToolCommand { Name = "Lighted mirror", PurchasePrice = 100m, Status = CollectionStatus.Wishlist });

        (await SummaryAsync()).TotalSpent.Should().Be(15.15m);
    }

    [Fact]
    public async Task Brands_are_put_together_however_they_are_written()
    {
        await AddAsync(Product("Volume mascara", "Bloom"));
        await AddAsync(Product("Velvet Lipstick", "Rose Atelier") with { Quantity = 2 });
        await AddAsync(Product("Rose Blush", "ROSE ATELIER"));
        await AddAsync(Product("Rose Oil", "rose atelier") with { Status = CollectionStatus.Wishlist, Quantity = 4 });
        await AddAsync(Product("Day cream", "Aurora") with { Status = CollectionStatus.Wishlist });
        await AddAsync(Product("Hand cream", "aster"));

        (await SummaryAsync()).Brands.Select(b => (b.Brand, b.OwnedProducts, b.WishlistProducts)).Should().Equal(
            [("Rose Atelier", 3, 1), ("aster", 1, 0), ("Bloom", 1, 0), ("Aurora", 0, 1)],
            "they are spelled as the first time, and the brand with the most products comes first");
    }

    [Fact]
    public async Task Owned_products_are_counted_by_category_and_usage_status()
    {
        await AddAsync(Product("Velvet Lipstick") with { Quantity = 2, UsageStatus = UsageStatus.InUse });
        await AddAsync(Product("Rose Blush") with { Category = ProductCategory.Cheeks, UsageStatus = UsageStatus.Unopened });
        await AddAsync(Product("Lip balm") with { UsageStatus = null });
        await AddAsync(Product("Lip oil") with { Status = CollectionStatus.Wishlist });

        var summary = await SummaryAsync();

        summary.OwnedProductsByCategory.Should().Equal(Enum.GetValues<ProductCategory>()
            .ToDictionary(category => category, category => category switch { ProductCategory.Lips => 3, ProductCategory.Cheeks => 1, _ => 0 }));
        summary.OwnedProductsByUsageStatus.Should().Equal(Enum.GetValues<UsageStatus>()
            .ToDictionary(status => status, status => status switch { UsageStatus.InUse => 2, UsageStatus.Unopened => 1, _ => 0 }));
    }

    [Theory]
    [InlineData(-400, true)]
    [InlineData(0, true)]
    [InlineData(59, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public async Task A_product_is_one_to_use_soon_from_60_days_before(int daysAhead, bool isSoon)
    {
        await AddAsync(Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(daysAhead) });

        (await SummaryAsync()).UseSoon.Select(p => p.UseBy).Should().Equal(isSoon ? [Today.AddDays(daysAhead)] : []);
    }

    [Fact]
    public async Task A_day_later_there_is_more_to_use_soon()
    {
        await AddAsync(Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(61) });
        (await SummaryAsync()).UseSoon.Should().BeEmpty();

        _time.Advance(TimeSpan.FromDays(1));

        (await SummaryAsync()).UseSoon.Should().ContainSingle();
    }

    [Fact]
    public async Task What_day_it_is_depends_on_the_local_time()
    {
        await AddAsync(Product("Velvet Lipstick") with { ExpiresOn = Today.AddDays(61) });

        // Already tomorrow where the server is.
        await _services.DisposeAsync();
        _services = CreateServices(new FakeTime(new DateTimeOffset(2026, 12, 23, 23, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(1)));

        (await SummaryAsync()).UseSoon.Should().ContainSingle();
    }

    [Fact]
    public async Task What_to_use_soon_is_sorted_by_day_and_leaves_out_what_is_not_used_any_more()
    {
        await AddAsync(Product("Volume mascara") with { UsageStatus = UsageStatus.InUse, OpenedOn = Today.AddMonths(-6), PeriodAfterOpeningMonths = 6 });
        await AddAsync(Product("velvet Lipstick") with { UsageStatus = UsageStatus.Unopened, ExpiresOn = Today.AddDays(30), Shade = "04 Rosewood" });
        await AddAsync(Product("Rose Blush") with { ExpiresOn = Today.AddDays(30) });
        await AddAsync(Product("Old powder") with { ExpiresOn = Today.AddDays(-30) });
        await AddAsync(Product("Finished") with { UsageStatus = UsageStatus.Finished, ExpiresOn = Today });
        await AddAsync(Product("Decluttered") with { UsageStatus = UsageStatus.Decluttered, ExpiresOn = Today });
        await AddAsync(Product("Wished for") with { Status = CollectionStatus.Wishlist, ExpiresOn = Today });
        await AddAsync(Product("Keeps for long") with { UsageStatus = UsageStatus.InUse, OpenedOn = Today, PeriodAfterOpeningMonths = 12 });
        await AddAsync(Product("Nobody knows"));

        var summary = await SummaryAsync();

        summary.UseSoon.Select(p => (p.Name, p.UseBy)).Should().Equal(
            ("Old powder", Today.AddDays(-30)),
            ("Volume mascara", Today),
            ("Rose Blush", Today.AddDays(30)),
            ("velvet Lipstick", Today.AddDays(30)));
        var lipstick = summary.UseSoon[^1];
        (lipstick.Brand, lipstick.Shade, lipstick.Category).Should().Be(("Rose Atelier", "04 Rosewood", ProductCategory.Lips));
        lipstick.Key.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Somebody_elses_collection_does_not_count()
    {
        await AddAsync(Product("Velvet Lipstick") with { PurchasePrice = 15m, ExpiresOn = Today });
        await AddAsync(new AddToolCommand { Name = "Powder puff" });

        _user.UserId = Guid.NewGuid().ToString();
        var summary = await SummaryAsync();

        (summary.OwnedProducts, summary.OwnedTools, summary.TotalSpent).Should().Be((0, 0, 0m));
        summary.Brands.Should().BeEmpty();
        summary.UseSoon.Should().BeEmpty();
    }

    private static AddProductCommand Product(string name, string brand = "Rose Atelier") =>
        new() { Name = name, Brand = brand, Category = ProductCategory.Lips };

    private Task AddAsync(ICommand command) => Dispatcher.SendAnyAsync(command);

    private Task<GetMyCollectionSummaryQueryReply> SummaryAsync() => Dispatcher.QueryAsync(new GetMyCollectionSummaryQuery());

    private sealed class FakeUserContext : IUserContext
    {
        public string UserId { get; set; } = Guid.NewGuid().ToString();
        public bool IsAdmin => false;
    }
}
