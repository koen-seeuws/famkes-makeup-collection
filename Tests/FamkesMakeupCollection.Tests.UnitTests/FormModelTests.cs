using System.ComponentModel.DataAnnotations;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Labels;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Tools;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>What the forms make of an item, and send back.</summary>
public class FormModelTests
{
    private static readonly Guid Red = Guid.NewGuid();
    private static readonly GetMyLabelsResponse Vegan = new() { Key = Guid.NewGuid(), Name = "Vegan", ProductCount = 1 };
    private static readonly GetMyLabelsResponse[] Labels = [new() { Key = Guid.NewGuid(), Name = "Holy grail", ProductCount = 0 }, Vegan];
    private static readonly Guid Satin = Guid.NewGuid();

    private static readonly GetMyProductsResponse Lipstick = new()
    {
        Key = Guid.NewGuid(), Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick", Line = "Velvet",
        ColourFamily = new() { Key = Red, Name = "Red" },
        Shade = "04 Rosewood", Finish = new() { Key = Satin, Name = "Satin" }, Edition = "Holiday 2026", Size = "3.5 g", Labels = [new() { Key = Vegan.Key, Name = "Vegan" }], Barcode = "3614273955539",
        Quantity = 2, Status = CollectionStatus.Owned, UsageStatus = UsageStatus.InUse, OpenedOn = new DateOnly(2026, 11, 1),
        PeriodAfterOpeningMonths = 18, ExpiresOn = new DateOnly(2028, 1, 31), PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m,
        PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.", ThumbnailUrl = "https://example.com/lipstick.png", UseBy = new DateOnly(2028, 1, 31)
    };

    private static readonly GetMyToolsResponse Brush = new()
    {
        Key = Guid.NewGuid(), Name = "Angled blush brush", Type = ToolType.Device, Brand = "Rose Atelier", Model = "F40", Colour = "Rose gold",
        Quantity = 2, Condition = ItemCondition.Worn, Status = CollectionStatus.Owned, PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m,
        PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.", ThumbnailUrl = "https://example.com/brush.png"
    };

    [Fact]
    public void Saving_a_product_without_changing_anything_sends_everything_back()
    {
        var form = ProductFormModel.From(Lipstick);

        form.ToAddRequest().Should().BeEquivalentTo(Lipstick, options => options.ExcludingMissingMembers());
        form.ToAddRequest().ColourFamilyKey.Should().Be(Red);
        form.ToAddRequest().LabelKeys.Should().Equal(Vegan.Key);
        form.ToAddRequest().FinishKey.Should().Be(Satin);
        form.ToUpdateRequest().Should().BeEquivalentTo(form.ToAddRequest(), options => options.ExcludingMissingMembers());
        form.UseBy.Should().Be(Lipstick.UseBy);
        IsValid(form).Should().BeTrue();
    }

    [Fact]
    public void Saving_a_tool_without_changing_anything_sends_everything_back()
    {
        var form = ToolFormModel.From(Brush);

        form.ToAddRequest().Should().BeEquivalentTo(Brush, options => options.ExcludingMissingMembers());
        form.ToUpdateRequest().Should().BeEquivalentTo(form.ToAddRequest(), options => options.ExcludingMissingMembers());
        IsValid(form).Should().BeTrue();
    }

    [Fact]
    public void A_wish_tells_what_is_left_out_when_it_is_saved()
    {
        var lipstick = ProductFormModel.From(Lipstick);
        var brush = ToolFormModel.From(Brush);
        lipstick.Removed.Should().BeEmpty();
        brush.Removed.Should().BeEmpty();

        lipstick.Status = brush.Status = CollectionStatus.Wishlist;

        lipstick.Removed.Should().Equal("price paid", "purchase date", "how you got it", "usage status", "opening date", "expiry date");
        brush.Removed.Should().Equal("price paid", "purchase date", "how you got it");
        new ProductFormModel { Status = CollectionStatus.Wishlist }.Removed.Should().BeEmpty();
    }

    [Fact]
    public void A_new_product_is_in_use_unless_the_user_says_something_else()
    {
        var form = ProductFormModel.ForNew(CollectionStatus.Owned);
        form.UsageStatus.Should().Be(UsageStatus.InUse);

        form.UsageStatus = UsageStatus.Unopened;
        form.ChangeStatus(CollectionStatus.Owned);
        form.ToAddRequest().UsageStatus.Should().Be(UsageStatus.Unopened);
    }

    [Fact]
    public void A_new_wish_is_in_use_once_it_is_in_the_collection()
    {
        var form = ProductFormModel.ForNew(CollectionStatus.Wishlist);
        form.UsageStatus.Should().BeNull();

        form.ChangeStatus(CollectionStatus.Owned);
        form.UsageStatus.Should().Be(UsageStatus.InUse);

        form.ChangeStatus(CollectionStatus.Wishlist);
        form.Removed.Should().BeEmpty("the user never filled in a usage status");
    }

    [Fact]
    public void A_usage_status_that_was_saved_is_not_dropped_unnoticed()
    {
        var form = ProductFormModel.From(Lipstick);

        form.ChangeStatus(CollectionStatus.Wishlist);

        form.Removed.Should().Contain("usage status");
        ProductFormModel.From(Lipstick with { UsageStatus = null }).UsageStatus.Should().BeNull("it is still not tracked");
    }

    [Fact]
    public void A_wish_is_sent_without_how_it_is_used_and_was_bought()
    {
        var form = ProductFormModel.From(Lipstick);
        form.Status = CollectionStatus.Wishlist;

        var request = form.ToAddRequest();

        (request.UsageStatus, request.OpenedOn, request.ExpiresOn, request.PurchaseDate, request.PurchasePrice, request.PurchaseOrigin)
            .Should().Be((null, null, null, null, null, null));
        request.RetailPrice.Should().Be(20m, "that is known before it is bought");
        request.PeriodAfterOpeningMonths.Should().Be(18);
        form.ToUpdateRequest().Should().BeEquivalentTo(request, options => options.ExcludingMissingMembers());
        form.UseBy.Should().BeNull();

        // It is still there for when that was a mistake.
        form.Status = CollectionStatus.Owned;
        form.ToAddRequest().PurchasePrice.Should().Be(15m);

        var tool = ToolFormModel.From(Brush);
        tool.Status = CollectionStatus.Wishlist;
        var toolRequest = tool.ToUpdateRequest();
        (toolRequest.PurchaseDate, toolRequest.PurchasePrice, toolRequest.PurchaseOrigin).Should().Be((null, null, null));
        toolRequest.RetailPrice.Should().Be(20m);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(UsageStatus.Unopened, false)]
    [InlineData(UsageStatus.InUse, true)]
    [InlineData(UsageStatus.Finished, true)]
    public void The_opening_date_is_only_sent_when_it_was_opened(UsageStatus? usageStatus, bool isSent)
    {
        var form = ProductFormModel.From(Lipstick);
        form.UsageStatus = usageStatus;
        form.ExpiresOn = null;

        form.ToAddRequest().OpenedOn.Should().Be(isSent ? new DateOnly(2026, 11, 1) : null);
        form.UseBy.Should().Be(isSent ? new DateOnly(2028, 5, 1) : null);
    }

    [Fact]
    public void An_empty_form_says_what_is_missing()
    {
        var results = new List<ValidationResult>();
        var form = new ProductFormModel();

        Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true).Should().BeFalse();

        results.Select(r => r.ErrorMessage).Should().Equal("Enter a name.", "Enter a brand.", "Choose a category.");
    }

    [Fact]
    public void A_barcode_fills_in_what_the_catalog_knows()
    {
        var form = new ProductFormModel { Shade = "04 Rosewood", PurchasePrice = 15m, Notes = "Soft." };

        form.Prefill(CatalogProduct.From(new FindProductByBarcodeResponse
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "ROSE ATELIER", Category = ProductCategory.Lips, Type = "Lipstick",
            Labels = ["Vegan"], PeriodAfterOpeningMonths = 18, ThumbnailUrl = "https://example.com/lipstick.png"
        }), ["Rose Atelier"], Labels);

        form.Should().BeEquivalentTo(new ProductFormModel
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick",
            LabelKeys = [Vegan.Key], PeriodAfterOpeningMonths = 18, ThumbnailUrl = "https://example.com/lipstick.png", Shade = "04 Rosewood",
            PurchasePrice = 15m, Notes = "Soft."
        });
        IsValid(form).Should().BeTrue();
    }

    [Fact]
    public void A_product_that_was_searched_fills_in_what_the_catalog_knows()
    {
        var form = new ProductFormModel { Shade = "04 Rosewood" };

        form.Prefill(CatalogProduct.From(new SearchCatalogProductsResponse
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "ROSE ATELIER", Category = ProductCategory.Lips, Type = "Lipsticks",
            Size = "3.5 g", Labels = ["Vegan"], PeriodAfterOpeningMonths = 18, PreviewUrl = "https://example.com/small.png",
            ThumbnailUrl = "https://example.com/lipstick.png"
        }), ["Rose Atelier"], Labels);

        form.Should().BeEquivalentTo(new ProductFormModel
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick",
            Size = "3.5 g", LabelKeys = [Vegan.Key], PeriodAfterOpeningMonths = 18, ThumbnailUrl = "https://example.com/lipstick.png", Shade = "04 Rosewood"
        });
        IsValid(form).Should().BeTrue();
    }

    [Fact]
    public void A_product_of_Makeup_API_fills_in_what_it_knows_and_keeps_the_barcode()
    {
        var form = new ProductFormModel { Barcode = "3614273955539", Size = "3.5 g" };

        form.Prefill(CatalogProduct.From(new SearchMakeupApiProductsResponse
        {
            Name = "Velvet Lipstick", Brand = "ROSE ATELIER", Category = ProductCategory.Lips, Type = "Lipstick", Labels = ["Vegan"],
            ThumbnailUrl = "https://example.com/lipstick.png"
        }), ["Rose Atelier"], Labels);

        form.Should().BeEquivalentTo(new ProductFormModel
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick",
            Size = "3.5 g", LabelKeys = [Vegan.Key], ThumbnailUrl = "https://example.com/lipstick.png"
        });
        IsValid(form).Should().BeTrue();
    }

    [Fact]
    public void What_the_catalog_does_not_know_is_left_as_it_is()
    {
        var form = ProductFormModel.From(Lipstick);

        form.Prefill(CatalogProduct.From(new SearchCatalogProductsResponse { Name = "Satin Lipstick" }), [], Labels);

        var expected = ProductFormModel.From(Lipstick);
        expected.Name = "Satin Lipstick";
        form.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void Only_labels_the_user_has_are_filled_in()
    {
        var form = new ProductFormModel();

        form.Prefill(CatalogProduct.From(new SearchCatalogProductsResponse { Name = "Satin Lipstick", Labels = ["Refillable", "VEGAN"] }), [], Labels);

        form.LabelKeys.Should().Equal(Vegan.Key);
    }

    private static bool IsValid(object form) => Validator.TryValidateObject(form, new ValidationContext(form), null, validateAllProperties: true);
}
