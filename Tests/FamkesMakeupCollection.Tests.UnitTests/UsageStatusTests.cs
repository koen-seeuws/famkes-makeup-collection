using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Validation.Validators.AddProduct;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>How far a product is through its life, and since when it is open.</summary>
public class UsageStatusTests
{
    private static readonly DateOnly OpeningDay = new(2026, 11, 20);
    private static readonly DateOnly ExpiryDay = new(2028, 6, 30);

    [Fact]
    public void AddProduct_WithoutUsageStatus_IsNotTracked()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        product.UsageStatus.Should().BeNull();
        product.OpenedOn.Should().BeNull();
    }

    [Theory]
    [InlineData(UsageStatus.Unopened)]
    [InlineData(UsageStatus.InUse)]
    [InlineData(UsageStatus.Finished)]
    [InlineData(UsageStatus.Decluttered)]
    public void AddProduct_WithUsageStatus_StoresIt(UsageStatus usageStatus)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, usageStatus: usageStatus);

        product.UsageStatus.Should().Be(usageStatus);
    }

    [Theory]
    [InlineData(UsageStatus.InUse)]
    [InlineData(UsageStatus.Finished)]
    [InlineData(UsageStatus.Decluttered)]
    public void AddProduct_Opened_KeepsTheOpeningDate(UsageStatus usageStatus)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, usageStatus: usageStatus, openedOn: OpeningDay);

        product.OpenedOn.Should().Be(OpeningDay);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(UsageStatus.Unopened)]
    public void AddProduct_NotOpened_HasNoOpeningDate(UsageStatus? usageStatus)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, usageStatus: usageStatus,
            openedOn: OpeningDay, periodAfterOpeningMonths: 12, expiresOn: ExpiryDay);

        product.OpenedOn.Should().BeNull();
        product.PeriodAfterOpeningMonths.Should().Be(12, "that is still true once it is opened");
        product.ExpiresOn.Should().Be(ExpiryDay, "it goes off unopened too");
        product.UseBy.Should().Be(ExpiryDay);
    }

    [Fact]
    public void AddProduct_OnWishlist_IsNotUsedYetAndDoesNotExpire()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, status: CollectionStatus.Wishlist,
            usageStatus: UsageStatus.InUse, openedOn: OpeningDay, periodAfterOpeningMonths: 12, expiresOn: ExpiryDay);

        product.UsageStatus.Should().BeNull();
        product.OpenedOn.Should().BeNull();
        product.ExpiresOn.Should().BeNull();
        product.UseBy.Should().BeNull();
        product.PeriodAfterOpeningMonths.Should().Be(12, "that is about any such product, not this one");
    }

    [Fact]
    public void AddProduct_UnknownUsageStatus_Throws()
    {
        var act = () => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, usageStatus: (UsageStatus)42);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("usageStatus");
    }

    [Fact]
    public void UpdateProduct_UnopenedAfterAll_DropsTheOpeningDate()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips,
            usageStatus: UsageStatus.InUse, openedOn: OpeningDay);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, usageStatus: UsageStatus.Unopened, openedOn: OpeningDay);

        product.UsageStatus.Should().Be(UsageStatus.Unopened);
        product.OpenedOn.Should().BeNull();
    }

    [Fact]
    public void UpdateProduct_BackToTheWishlist_DropsHowItIsUsed()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips,
            usageStatus: UsageStatus.InUse, openedOn: OpeningDay, expiresOn: ExpiryDay);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, status: CollectionStatus.Wishlist,
            usageStatus: UsageStatus.InUse, openedOn: OpeningDay, expiresOn: ExpiryDay);

        (product.UsageStatus, product.OpenedOn, product.ExpiresOn).Should().Be((null, null, null));
    }

    [Fact]
    public void AcquireProduct_IsInUseFromThenOn()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, status: CollectionStatus.Wishlist,
            usageStatus: UsageStatus.InUse, openedOn: OpeningDay, periodAfterOpeningMonths: 12);

        product = product.Acquire(new DateOnly(2026, 11, 27), 40m);

        product.UsageStatus.Should().Be(UsageStatus.InUse);
        product.OpenedOn.Should().BeNull("nobody said when");
        product.PeriodAfterOpeningMonths.Should().Be(12);
    }

    [Fact]
    public void AddProductCommand_WithUnknownUsageStatus_IsInvalid()
    {
        var result = new AddProductCommandInputValidator().Validate(new AddProductCommand
        {
            Name = "Velvet Lipstick",
            Brand = "Rose Atelier",
            Category = ProductCategory.Lips,
            UsageStatus = (UsageStatus)42
        });

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(AddProductCommand.UsageStatus));
    }
}
