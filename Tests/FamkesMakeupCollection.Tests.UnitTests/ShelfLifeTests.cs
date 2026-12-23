using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using ProductShelfLife = FamkesMakeupCollection.Core.Domain.Abstractions.ProductShelfLife;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>How long products still keep, as the browser app shows it.</summary>
public class ShelfLifeTests
{
    [Fact]
    public void The_browser_app_works_out_the_same_day_as_the_domain()
    {
        DateOnly?[] openingDays = [null, new(2026, 1, 31), new(2024, 2, 29), new(2026, 8, 31), new(2027, 1, 31), new(9999, 7, 1)];
        int?[] periods = [null, 1, 6, 12, CollectionItemLimits.MaxPeriodAfterOpeningMonths];
        DateOnly?[] expiryDays = [null, new(2026, 2, 28), new(2027, 2, 28), new(2030, 1, 1)];

        foreach (var openedOn in openingDays)
        foreach (var months in periods)
        foreach (var expiresOn in expiryDays)
            ShelfLife.UseBy(openedOn, months, expiresOn).Should().Be(ProductShelfLife.UseBy(openedOn, months, expiresOn),
                $"it was opened on {openedOn}, keeps for {months} months and expires on {expiresOn}");
    }

    [Theory]
    [InlineData(null, false, false)]
    [InlineData(UsageStatus.Unopened, false, false)]
    [InlineData(UsageStatus.InUse, true, false)]
    [InlineData(UsageStatus.Finished, true, true)]
    [InlineData(UsageStatus.Decluttered, true, true)]
    public void The_usage_status_tells_whether_it_is_opened_and_done(UsageStatus? status, bool isOpened, bool isDone)
    {
        status.HasBeenOpened().Should().Be(isOpened);
        status.IsDone().Should().Be(isDone);
    }

    [Theory]
    [InlineData(CollectionStatus.Owned, null, true)]
    [InlineData(CollectionStatus.Owned, UsageStatus.Unopened, true)]
    [InlineData(CollectionStatus.Owned, UsageStatus.InUse, true)]
    [InlineData(CollectionStatus.Owned, UsageStatus.Finished, false)]
    [InlineData(CollectionStatus.Owned, UsageStatus.Decluttered, false)]
    [InlineData(CollectionStatus.Wishlist, null, false)]
    public void How_long_it_keeps_only_matters_while_it_is_used(CollectionStatus status, UsageStatus? usageStatus, bool isRelevant)
    {
        var useBy = new DateOnly(2027, 1, 31);
        var product = new GetMyProductsResponse
        {
            Key = Guid.NewGuid(), Name = "Day cream", Brand = "Rose Atelier", Category = ProductCategory.Skincare, Status = status,
            UsageStatus = usageStatus, UseBy = useBy
        };

        product.RelevantUseBy().Should().Be(isRelevant ? useBy : null);
    }

    [Theory]
    [InlineData(-2, true, true)]
    [InlineData(2, false, true)]
    [InlineData(ShelfLife.SoonDays - 1, false, true)]
    [InlineData(ShelfLife.SoonDays + 2, false, false)]
    public void A_day_can_be_soon_or_past(int daysAhead, bool isPast, bool isSoonOrPast)
    {
        // The browser's own clock; a day of room, for when it gets midnight during the test.
        var day = DateOnly.FromDateTime(DateTime.Today).AddDays(daysAhead);

        ShelfLife.IsPast(day).Should().Be(isPast);
        ShelfLife.IsSoonOrPast(day).Should().Be(isSoonOrPast);
    }

    [Fact]
    public void Soon_is_as_many_days_as_on_the_dashboard() => ShelfLife.SoonDays.Should().Be(60, "CollectionSummaryTests checks the server");
}
