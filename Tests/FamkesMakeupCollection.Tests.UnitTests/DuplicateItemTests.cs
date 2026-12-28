using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Tools;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Duplicating an item opens the form for a new one with everything about the original in it. What the form doesn't know
/// is lost, so these tests also fail when an item gets another detail that is left out of the form, or not filled in here.
/// </summary>
public class DuplicateItemTests
{
    private static readonly GetMyProductsResponse Product = new()
    {
        Key = Guid.NewGuid(),
        Name = "Velvet Lipstick",
        Brand = "Rose Atelier",
        Category = ProductCategory.Lips,
        Type = "Lipstick",
        Line = "Velvet",
        ColourFamily = new() { Key = Guid.NewGuid(), Name = "Red" },
        Shade = "04 Rosewood",
        Finish = new() { Key = Guid.NewGuid(), Name = "Satin" },
        Edition = "Holiday 2026",
        Size = "3.5 g",
        Labels = [new() { Key = Guid.NewGuid(), Name = "Vegan" }, new() { Key = Guid.NewGuid(), Name = "Refillable" }],
        Barcode = "3614273955539",
        Quantity = 2,
        UsageStatus = UsageStatus.InUse,
        OpenedOn = new DateOnly(2026, 11, 1),
        PeriodAfterOpeningMonths = 18,
        ExpiresOn = new DateOnly(2028, 1, 31),
        PurchaseDate = new DateOnly(2026, 10, 30),
        RetailPrice = 20m,
        PurchasePrice = 15m,
        PurchaseOrigin = PurchaseOrigin.Gift,
        Notes = "Soft.",
        ThumbnailUrl = "https://example.com/lipstick.png"
    };

    private static readonly GetMyToolsResponse Tool = new()
    {
        Key = Guid.NewGuid(),
        Name = "Lash curler",
        Type = ToolType.LashCurler,
        Brand = "Rose Atelier",
        Model = "F40",
        Colour = "Rose gold",
        Quantity = 2,
        Condition = ItemCondition.Worn,
        PurchaseDate = new DateOnly(2026, 10, 30),
        RetailPrice = 20m,
        PurchasePrice = 15m,
        PurchaseOrigin = PurchaseOrigin.Gift,
        Notes = "The hinge squeaks.",
        ThumbnailUrl = "https://example.com/curler.png"
    };

    [Fact]
    public void A_copy_of_a_product_has_every_detail_of_the_original() =>
        ExpectEveryDetail(Product, ProductFormModel.From(Product).ToAddRequest(), new ProductFormModel().ToAddRequest());

    [Fact]
    public void A_copy_of_a_tool_has_every_detail_of_the_original() =>
        ExpectEveryDetail(Tool, ToolFormModel.From(Tool).ToAddRequest(), new ToolFormModel().ToAddRequest());

    [Fact]
    public void A_copy_has_the_status_of_the_original()
    {
        ProductFormModel.From(Product with { Status = CollectionStatus.Wishlist }).ToAddRequest().Status.Should().Be(CollectionStatus.Wishlist);
        ToolFormModel.From(Tool with { Status = CollectionStatus.Wishlist }).ToAddRequest().Status.Should().Be(CollectionStatus.Wishlist);
    }

    /// <param name="copy">What the server is sent when the copy is saved.</param>
    /// <param name="empty">What it would be sent for a form nothing is filled in.</param>
    private static void ExpectEveryDetail<TItem, TRequest>(TItem original, TRequest copy, TRequest empty)
    {
        // Which picture is the thumbnail is not up to the form's fields.
        foreach (var detail in typeof(TRequest).GetProperties().Where(p => p.Name != nameof(AddProductRequest.ThumbnailPictureIndex)))
        {
            var value = detail.GetValue(copy);
            value.Should().BeEquivalentTo(ValueOf(original, detail.Name), $"the {detail.Name} is copied");

            // An item that was bought is owned, like in an empty form.
            if (detail.Name != nameof(AddProductRequest.Status))
                value.Should().NotBeEquivalentTo(detail.GetValue(empty), $"only then it shows that the {detail.Name} is copied");
        }
    }

    /// <summary>A product comes with the names of its colour family, finish and labels, and is sent with only their keys.</summary>
    private static object? ValueOf<TItem>(TItem item, string detail) => (item, detail) switch
    {
        (GetMyProductsResponse product, nameof(AddProductRequest.ColourFamilyKey)) => product.ColourFamily!.Key,
        (GetMyProductsResponse product, nameof(AddProductRequest.FinishKey)) => product.Finish!.Key,
        (GetMyProductsResponse product, nameof(AddProductRequest.LabelKeys)) => product.Labels.Select(label => label.Key),
        _ => typeof(TItem).GetProperty(detail)!.GetValue(item)
    };
}
