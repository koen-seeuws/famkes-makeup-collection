using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Validation.Validators.AddTool;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class PurchaseOriginTests
{
    private static readonly DateOnly Today = new(2026, 11, 27);

    [Fact]
    public void AddProduct_WithoutOrigin_IsUnknown()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        product.PurchaseOrigin.Should().BeNull();
    }

    [Theory]
    [InlineData(PurchaseOrigin.New)]
    [InlineData(PurchaseOrigin.Gift)]
    [InlineData(PurchaseOrigin.Secondhand)]
    public void AddProduct_OwnedWithOrigin_StoresIt(PurchaseOrigin origin)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, purchaseOrigin: origin);

        product.PurchaseOrigin.Should().Be(origin);
    }

    [Fact]
    public void AddProduct_OnWishlist_HasNoOrigin()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, status: CollectionStatus.Wishlist,
            purchaseOrigin: PurchaseOrigin.Gift);

        product.PurchaseOrigin.Should().BeNull();
    }

    [Fact]
    public void AddProduct_WithUnknownOrigin_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, purchaseOrigin: (PurchaseOrigin)42))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("purchaseOrigin");
    }

    [Fact]
    public void UpdateProduct_ChangesTheOrigin()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, purchaseOrigin: PurchaseOrigin.New);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, purchaseOrigin: PurchaseOrigin.Gift);

        product.PurchaseOrigin.Should().Be(PurchaseOrigin.Gift);
    }

    [Fact]
    public void AddTool_WithOrigin_StoresIt()
    {
        var tool = Tool.Create(Owner, "Angled blush brush", purchaseOrigin: PurchaseOrigin.Secondhand);

        tool.PurchaseOrigin.Should().Be(PurchaseOrigin.Secondhand);
    }

    [Fact]
    public void UpdateTool_OnWishlist_DropsTheOrigin()
    {
        var tool = Tool.Create(Owner, "Angled blush brush", purchaseOrigin: PurchaseOrigin.New);

        tool = tool.Update("Angled blush brush", status: CollectionStatus.Wishlist, purchaseOrigin: PurchaseOrigin.New);

        tool.PurchaseOrigin.Should().BeNull();
    }

    [Fact]
    public void AcquireProduct_WithOrigin_StoresIt()
    {
        var wished = SomeProduct(status: CollectionStatus.Wishlist);

        var acquired = wished.Acquire(Today, 0m, PurchaseOrigin.Gift);

        acquired.PurchaseOrigin.Should().Be(PurchaseOrigin.Gift);
    }

    [Fact]
    public void AcquireTool_WithOrigin_StoresIt()
    {
        var wished = SomeTool(status: CollectionStatus.Wishlist);

        var acquired = wished.Acquire(Today, 12m, PurchaseOrigin.Secondhand);

        acquired.PurchaseOrigin.Should().Be(PurchaseOrigin.Secondhand);
    }

    [Fact]
    public void AddToolCommand_WithUnknownOrigin_IsInvalid()
    {
        var result = new AddToolCommandInputValidator().Validate(new AddToolCommand
        {
            Name = "Angled blush brush",
            PurchaseOrigin = (PurchaseOrigin)42
        });

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(AddToolCommand.PurchaseOrigin));
    }
}
