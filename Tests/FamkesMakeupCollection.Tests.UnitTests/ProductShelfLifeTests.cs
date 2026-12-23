using System.Globalization;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class ProductShelfLifeTests
{
    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("2026-03-15", 12, null, "2027-03-15")]
    [InlineData("2026-03-15", null, null, null)] // Nobody knows how long it keeps.
    [InlineData(null, 12, null, null)] // It is not open yet.
    [InlineData(null, null, "2027-01-31", "2027-01-31")]
    [InlineData("2026-03-15", null, "2027-01-31", "2027-01-31")]
    [InlineData(null, 12, "2027-01-31", "2027-01-31")]
    [InlineData("2026-03-15", 6, "2027-01-31", "2026-09-15")] // Open for too long before it expires...
    [InlineData("2026-12-01", 6, "2027-01-31", "2027-01-31")] // ...or the other way around.
    [InlineData("2026-07-31", 6, "2027-01-31", "2027-01-31")] // Both on the same day.
    [InlineData("2026-01-31", 1, null, "2026-02-28")]
    [InlineData("2024-02-29", 12, null, "2025-02-28")]
    [InlineData("2026-08-31", 6, null, "2027-02-28")]
    [InlineData("9999-06-30", 6, null, "9999-12-30")]
    [InlineData("9999-07-01", 6, null, "9999-12-31")] // The last day there is.
    [InlineData("9999-12-31", 60, "2027-01-31", "2027-01-31")]
    public void A_product_is_best_used_by_whichever_comes_first(string? openedOn, int? months, string? expiresOn, string? expected) =>
        ProductShelfLife.UseBy(Date(openedOn), months, Date(expiresOn)).Should().Be(Date(expected));

    [Fact]
    public void A_product_works_out_its_own_day()
    {
        var product = Product.Create(Owner, "Volume mascara", "Rose Atelier", ProductCategory.Eyes, usageStatus: UsageStatus.InUse,
            openedOn: new DateOnly(2026, 10, 1), periodAfterOpeningMonths: 6, expiresOn: new DateOnly(2028, 1, 1));

        product.UseBy.Should().Be(new DateOnly(2027, 4, 1));
        (product with { PeriodAfterOpeningMonths = null }).UseBy.Should().Be(new DateOnly(2028, 1, 1));
        (product with { ExpiresOn = null, OpenedOn = null }).UseBy.Should().BeNull();
    }

    [Fact]
    public void A_product_cannot_have_been_opened_in_the_future()
    {
        var create = (int daysAhead) => Product.Create(Owner, "Volume mascara", "Rose Atelier", ProductCategory.Eyes, usageStatus: UsageStatus.InUse,
            openedOn: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(daysAhead));

        create.Invoking(c => c(0)).Should().NotThrow();
        create.Invoking(c => c(1)).Should().NotThrow("it is already tomorrow somewhere in the world");
        // A day of room, for when it gets midnight during the test.
        create.Invoking(c => c(3)).Should().Throw<ArgumentException>().WithMessage("A product cannot have been opened in the future.*");
    }

    internal static DateOnly? Date(string? text) =>
        text is null ? null : DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
