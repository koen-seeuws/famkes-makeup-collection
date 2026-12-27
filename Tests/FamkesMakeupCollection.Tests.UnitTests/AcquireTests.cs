using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class AcquireTests
{
    private static readonly DateOnly Today = new(2026, 11, 26);

    [Fact]
    public void AcquireProduct_WishlistProduct_BecomesOwnedWithPurchaseDetails()
    {
        var wished = SomeProduct("Rose Blush", CollectionStatus.Wishlist) with { Shade = "Peony", Notes = "For the wedding." };

        var acquired = wished.Acquire(Today, 32.50m, PurchaseOrigin.New);

        acquired.Should().BeEquivalentTo(wished with
        {
            Status = CollectionStatus.Owned, UsageStatus = UsageStatus.InUse, PurchaseDate = Today, PurchasePrice = 32.50m,
            PurchaseOrigin = PurchaseOrigin.New
        }, options => options.ComparingRecordsByMembers());
    }

    [Fact]
    public void AcquireProduct_WithoutPrice_IsAllowed()
    {
        var wished = SomeProduct(status: CollectionStatus.Wishlist);

        var acquired = wished.Acquire(Today, null);

        acquired.PurchasePrice.Should().BeNull();
    }

    [Fact]
    public void AcquireProduct_AlreadyOwned_ThrowsInvalidOperationException()
    {
        var owned = SomeProduct(status: CollectionStatus.Owned);

        owned.Invoking(p => p.Acquire(Today, 10m)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AcquireProduct_NegativePrice_Throws()
    {
        var wished = SomeProduct(status: CollectionStatus.Wishlist);

        wished.Invoking(p => p.Acquire(Today, -5m)).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void AcquireTool_WishlistTool_BecomesOwnedWithPurchaseDetails()
    {
        var wished = SomeTool(status: CollectionStatus.Wishlist);

        var acquired = wished.Acquire(Today, 25m, PurchaseOrigin.Gift);

        acquired.Should().BeEquivalentTo(wished with
        {
            Status = CollectionStatus.Owned, PurchaseDate = Today, PurchasePrice = 25m, PurchaseOrigin = PurchaseOrigin.Gift
        }, options => options.ComparingRecordsByMembers());
    }

    [Fact]
    public void AcquireTool_AlreadyOwned_ThrowsInvalidOperationException()
    {
        var owned = SomeTool();

        owned.Invoking(t => t.Acquire(Today, null)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AcquireTool_NegativePrice_Throws()
    {
        var wished = SomeTool(status: CollectionStatus.Wishlist);

        wished.Invoking(t => t.Acquire(Today, -5m)).Should().Throw<ArgumentOutOfRangeException>();
    }
}
