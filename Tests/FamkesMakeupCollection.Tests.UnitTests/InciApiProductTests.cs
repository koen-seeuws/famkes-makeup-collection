using System.Text.Json;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.InciApi;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Turning what INCI API knows about a product into what this app knows about products.</summary>
public class InciApiProductTests
{
    [Theory]
    // The most specific part of the path tells, whatever the kind of product.
    [InlineData("Cosmetics > Makeup > Lips > Lipstick", "makeup", ProductCategory.Lips)]
    [InlineData("Skincare > Lip balm", "skincare", ProductCategory.Lips)]
    [InlineData("Cosmetics > Makeup > Eyes > Mascara", "makeup", ProductCategory.Eyes)]
    [InlineData("Makeup > Eyes > Brow gel", "makeup", ProductCategory.Brows)]
    [InlineData("Makeup > Eyes > Eyebrow pencil", "makeup", ProductCategory.Brows)]
    [InlineData("Makeup > Face > Blush", "makeup", ProductCategory.Cheeks)]
    [InlineData("Makeup > Face > Bronzer", "makeup", ProductCategory.Cheeks)]
    [InlineData("Makeup > Face > Foundation", "makeup", ProductCategory.Face)]
    [InlineData("Makeup > Face > BB-cream", "makeup", ProductCategory.Face)]
    [InlineData("Nails > Nail polish remover", "nailcare", ProductCategory.Nails)]
    [InlineData("Makeup > Eyes > Makeup remover", "makeup", ProductCategory.Skincare)]
    [InlineData("Hair > Hair perfume", "fragrance", ProductCategory.Hair)]
    [InlineData("Skincare > Sunscreen", "skincare", ProductCategory.SunCare)]
    [InlineData("Body > Hand cream", "skincare", ProductCategory.Body)]
    [InlineData("Fragrances > Eau de toilette", null, ProductCategory.Fragrance)]
    // Then the kind of product.
    [InlineData("Serum", "haircare", ProductCategory.Hair)]
    [InlineData("Serum", "skincare", ProductCategory.Skincare)]
    [InlineData("Lotion", "bodycare", ProductCategory.Body)]
    [InlineData("Set", "Fragrance", ProductCategory.Fragrance)]
    [InlineData("", "nailcare", ProductCategory.Nails)]
    [InlineData("", "suncare", ProductCategory.SunCare)]
    [InlineData("Toothpaste", "oralcare", ProductCategory.Other)]
    // And only then words that can be about anything.
    [InlineData("Serum", null, ProductCategory.Skincare)]
    [InlineData("Cosmetics > Makeup > Eyes > Palette", "makeup", ProductCategory.Eyes)]
    [InlineData("Cosmetics > Makeup > Face > Primer", "makeup", ProductCategory.Face)]
    // Otherwise it is not known.
    [InlineData("Cosmetics > Makeup", "makeup", null)]
    [InlineData("Clips", "makeup", null)]
    [InlineData("Something else", "petcare", null)]
    [InlineData("", null, null)]
    public void The_category_comes_from_the_path_and_the_kind_of_product(string path, string? vertical, ProductCategory? expected) =>
        CatalogCategories.CategoryOf(Path(path), vertical).Should().Be(expected);

    [Theory]
    [InlineData("Cosmetics > Makeup > Lips > Lipstick", "Lipstick")]
    [InlineData("Lip balm", "Lip balm")]
    [InlineData("Cosmetics > Makeup > Lips", null)]
    [InlineData("Cosmetics > Skin-Care", null)]
    [InlineData("", null)]
    public void The_type_is_the_last_part_unless_that_only_groups_products(string path, string? expected) =>
        CatalogCategories.TypeOf(Path(path)).Should().Be(expected);

    [Theory]
    [InlineData("12M", 12)]
    [InlineData(" 12 m ", 12)]
    [InlineData("6 months", 6)]
    [InlineData("1 month", 1)]
    [InlineData("24", 24)]
    [InlineData("12.0", 12)]
    [InlineData("1 year", 12)]
    [InlineData("2Y", 24)]
    [InlineData("5 years", 60)]
    [InlineData("60M", 60)]
    [InlineData("61M", null)]
    [InlineData("6 years", null)]
    [InlineData("999 years", null)]
    [InlineData("0M", null)]
    [InlineData("-6M", null)]
    [InlineData("12 weeks", null)]
    [InlineData("6-12M", null)]
    [InlineData("99999999999M", null)]
    [InlineData("unknown", null)]
    [InlineData(null, null)]
    public void The_period_after_opening_is_read_in_months(string? text, int? expected) => CatalogTexts.ToMonths(text).Should().Be(expected);

    [Theory]
    [InlineData("30", "SPF 30")]
    [InlineData("SPF30", "SPF 30")]
    [InlineData("spf 50+", "SPF 50+")]
    [InlineData("50 +", "SPF 50+")]
    [InlineData("15.0", "SPF 15")]
    [InlineData("0", null)]
    [InlineData("none", null)]
    [InlineData("UVA", null)]
    [InlineData("9999", null)]
    [InlineData(null, null)]
    public void The_sun_protection_factor_becomes_the_last_label(string? spf, string? expected) =>
        InciApiProducts.ToLabels(["Vegan"], spf).Should().Equal(expected is null ? ["Vegan"] : ["Vegan", expected]);

    [Fact]
    public void Labels_are_the_ones_a_product_can_have()
    {
        InciApiProducts.ToLabels(["Vegan", "spf30", "VEGAN", new string('x', CollectionItemLimits.MaxShortTextLength + 1), "Refillable"], "30")
            .Should().Equal("Vegan", "Refillable", "SPF 30");

        var many = Enumerable.Range(1, 20).Select(i => $"Label {i}").ToList();
        InciApiProducts.ToLabels(many, null).Should().Equal(many.Take(CollectionItemLimits.MaxLabels));
        InciApiProducts.ToLabels(many, "50").Should().Equal([.. many.Take(CollectionItemLimits.MaxLabels - 1), "SPF 50"]);
    }

    [Fact]
    public void Texts_that_are_too_long_are_cut_off()
    {
        var reply = InciApiProducts.ToReply(Barcode.Parse("12345678"), new InciApiProduct
        {
            Name = new string('n', 300), Brand = new string('b', CollectionItemLimits.MaxShortTextLength - 1) + " and more", Category = [new string('t', 300)]
        })!;

        reply.Name.Should().HaveLength(CollectionItemLimits.MaxNameLength);
        reply.Brand.Should().Be(new string('b', CollectionItemLimits.MaxShortTextLength - 1), "a space is not left at the end");
        reply.Type.Should().HaveLength(CollectionItemLimits.MaxShortTextLength);
    }

    /// <summary>Subscriptions without pictures don't get the list at all.</summary>
    [Theory]
    [InlineData("""{ "name": "Day cream" }""", null)]
    [InlineData("""{ "name": "Day cream", "imageUrls": null }""", null)]
    [InlineData("""{ "name": "Day cream", "imageUrls": [] }""", null)]
    [InlineData("""{ "name": "Day cream", "imageUrls": ["https://images.example.com/1.jpg", "https://images.example.com/2.jpg"] }""", "https://images.example.com/1.jpg")]
    [InlineData("""{ "name": "Day cream", "imageUrls": ["http://images.example.com/1.jpg", "2.jpg", "javascript:alert(3)", null, "https://images.example.com/5.jpg"] }""", "https://images.example.com/5.jpg")]
    public void The_picture_is_the_first_one_that_a_browser_can_show(string product, string? expected) =>
        InciApiProducts.ToReply(Barcode.Parse("12345678"), Read($$"""{ "product": {{product}} }""")!)!.ThumbnailUrl.Should().Be(expected);

    [Theory]
    [InlineData("""{ "spf": 30 }""", "30")]
    [InlineData("""{ "spf": "50+" }""", "50+")]
    [InlineData("""{ "spf": true }""", null)]
    [InlineData("""{ "spf": { "value": 30 } }""", null)]
    [InlineData("""{ "spf": " " }""", null)]
    [InlineData("""{ "spf": null }""", null)]
    [InlineData("""{}""", null)]
    [InlineData("[]", null)]
    [InlineData("null", null)]
    [InlineData("\"30\"", null)]
    public void Details_of_another_type_than_expected_are_not_known(string details, string? expected)
    {
        var product = Read($$"""{ "product": { "name": "Day cream", "details": {{details}} } }""")!;

        product.Name.Should().Be("Day cream");
        product.Spf.Should().Be(expected);
    }

    [Theory]
    [InlineData("""["Vegan", " Refillable "]""", "Vegan", "Refillable")]
    [InlineData("\"Vegan\"", "Vegan")]
    [InlineData("""["Vegan", null, 30, "", { "name": "Refillable" }, ["Organic"], false]""", "Vegan", "30")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("true")]
    public void Lists_are_read_as_far_as_they_can_be(string json, params string[] expected)
    {
        var product = Read($$"""{ "product": { "name": "Day cream", "labels": {{json}}, "category": {{json}} } }""")!;

        product.Labels.Should().Equal(expected);
        product.Category.Should().Equal(expected);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{ "product": null }""")]
    [InlineData("""{ "product": [] }""")]
    [InlineData("""{ "product": "Day cream" }""")]
    [InlineData("""[]""")]
    [InlineData("null")]
    public void A_reply_without_a_product_has_none(string json) => Read(json).Should().BeNull();

    private static InciApiProduct? Read(string json) => InciApiProduct.Read(JsonSerializer.Deserialize<JsonElement>(json));

    private static string[] Path(string path) => path.Split('>', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
