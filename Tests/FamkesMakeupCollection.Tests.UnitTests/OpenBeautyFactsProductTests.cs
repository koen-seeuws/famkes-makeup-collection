using System.Text.Json;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Turning what Open Beauty Facts knows about a product into what this app knows about products.</summary>
public class OpenBeautyFactsProductTests
{
    /// <summary>As they are on real products: mostly in English, but people can type anything in any language.</summary>
    [Theory]
    [InlineData("en:makeup en:lip-makeup en:lipsticks nl:Beauty nl:Lipmake-up", ProductCategory.Lips, "Lipsticks")]
    [InlineData("en:eyes en:makeup en:eyes-makeup en:mascara nl:Beauty", ProductCategory.Eyes, "Mascara")]
    [InlineData("en:face en:lip-balms", ProductCategory.Lips, "Lip balms")]
    [InlineData("en:face en:suncare en:facial-creams en:in-sun-protections en:sunscreen", ProductCategory.SunCare, "Sunscreen")]
    [InlineData("en:makeup en:incorrect-product-type en:lip-makeup en:lipsticks en:non-food-products en:open-beauty-facts", ProductCategory.Lips, "Lipsticks")]
    [InlineData("en:makeup en:lip-makeup en:lipsticks en:Cosmetics", ProductCategory.Lips, "Lipsticks")]
    [InlineData("nl:Beauty nl:Foundation nl:Make-up", ProductCategory.Face, null)]
    [InlineData("nl:Beauty nl:Lipgloss nl:Lipmake-up nl:Make-up", ProductCategory.Lips, null)]
    [InlineData("en:non-food-products en:open-beauty-facts", null, null)]
    [InlineData("en: makeup :", null, null)]
    [InlineData("", null, null)]
    public void The_category_and_type_come_from_the_categories(string categories, ProductCategory? category, string? type)
    {
        var reply = OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct
        {
            Name = "Something", Categories = categories.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        })!;

        reply.Category.Should().Be(category);
        reply.Type.Should().Be(type);
    }

    [Fact]
    public void Only_labels_that_say_something_about_the_product_are_kept()
    {
        var reply = OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct
        {
            Name = "Something", Labels = ["en:no-gluten", "en:green-dot", "fr:Cruelty Free", "en:Crueltyfree", "en:made-in-italy", "en:vegan", "en:With antioxidants"]
        })!;

        reply.Labels.Should().Equal("Gluten-free", "Cruelty-free", "Vegan");
    }

    [Theory]
    [InlineData("Maybelline", "Maybelline")]
    [InlineData("Maybelline, L'OREAL NORGE AS", "Maybelline")]
    [InlineData(" , Nivea", "Nivea")]
    [InlineData(",", null)]
    [InlineData(null, null)]
    public void The_first_brand_is_used(string? brands, string? expected) =>
        OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct { Name = "Something", Brands = brands })!.Brand.Should().Be(expected);

    [Theory]
    [InlineData("en:12-months", 12)]
    [InlineData("12m", 12)]
    [InlineData("3", 3)]
    [InlineData("en:soon", null)]
    [InlineData(null, null)]
    public void The_period_after_opening_is_read_in_months(string? period, int? expected) =>
        OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct { Name = "Something", PeriodAfterOpening = period })!
            .PeriodAfterOpeningMonths.Should().Be(expected);

    [Theory]
    [InlineData("https://images.example.com/front.jpg", true)]
    [InlineData("http://images.example.com/front.jpg", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/front.jpg", false)]
    [InlineData(null, false)]
    public void Only_a_picture_on_the_web_is_used(string? url, bool isUsed)
    {
        var reply = OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct { Name = "Something", ImageUrl = url, SmallImageUrl = url })!;

        reply.ThumbnailUrl.Should().Be(isUsed ? url : null);
        reply.PreviewUrl.Should().Be(isUsed ? url : null);
    }

    [Theory]
    [InlineData("3600531143459", "3600531143459")]
    [InlineData("17", null)]
    [InlineData("internal-code", null)]
    [InlineData(null, null)]
    public void A_code_that_is_not_a_barcode_is_left_out(string? code, string? expected) =>
        OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct { Name = "Something", Code = code })!.Barcode.Should().Be(expected);

    [Fact]
    public void Texts_that_are_too_long_are_cut_off()
    {
        var tooLong = new string('x', 300);

        var reply = OpenBeautyFactsProducts.ToReply(new OpenBeautyFactsProduct
        {
            Name = tooLong, Brands = tooLong, Quantity = tooLong, Categories = [$"en:{tooLong}"], ImageUrl = $"https://example.com/{new string('x', 500)}"
        })!;

        reply.Name.Should().HaveLength(CollectionItemLimits.MaxNameLength);
        new[] { reply.Brand, reply.Size, reply.Type }.Should().OnlyContain(text => text!.Length == CollectionItemLimits.MaxShortTextLength);
        reply.ThumbnailUrl.Should().BeNull("half a URL is no use");
    }

    [Fact]
    public void Details_of_another_type_than_expected_are_not_known()
    {
        using var reply = JsonDocument.Parse("""
            { "products": [
              { "code": 12345678, "product_name": "Day cream", "brands": ["Nivea"], "categories_tags": "en:face", "labels_tags": [null, 1, {}], "quantity": 50 },
              "not a product"
            ] }
            """);

        var products = OpenBeautyFactsProduct.ReadAll(reply.RootElement);

        products.Should().HaveCount(2);
        products[0].Should().BeEquivalentTo(new OpenBeautyFactsProduct { Code = "12345678", Name = "Day cream", Labels = ["1"], Quantity = "50" });
        products[1].Should().BeEquivalentTo(new OpenBeautyFactsProduct());
    }
}
