using System.Text.Json;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.MakeupApi;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Turning what Makeup API knows about a product into what this app knows about products.</summary>
public class MakeupApiProductTests
{
    /// <summary>All types there are, with the categories that make a difference.</summary>
    [Theory]
    [InlineData("blush", "powder", ProductCategory.Cheeks, "Blush")]
    [InlineData("bronzer", null, ProductCategory.Cheeks, "Bronzer")]
    [InlineData("eyebrow", "pencil", ProductCategory.Brows, "Brow pencil")]
    [InlineData("eyebrow", null, ProductCategory.Brows, null)]
    [InlineData("eyeliner", "gel", ProductCategory.Eyes, "Eyeliner")]
    [InlineData("eyeshadow", null, ProductCategory.Eyes, "Eyeshadow")]
    [InlineData("eyeshadow", "palette", ProductCategory.Eyes, "Eyeshadow palette")]
    [InlineData("foundation", "liquid", ProductCategory.Face, "Foundation")]
    [InlineData("foundation", "bb_cc", ProductCategory.Face, "BB cream")]
    [InlineData("foundation", "concealer", ProductCategory.Face, "Concealer")]
    [InlineData("foundation", "contour", ProductCategory.Cheeks, "Contour")]
    [InlineData("foundation", "highlighter", ProductCategory.Cheeks, "Highlighter")]
    [InlineData("lip_liner", "pencil", ProductCategory.Lips, "Lip liner")]
    [InlineData("lipstick", "lipstick", ProductCategory.Lips, "Lipstick")]
    [InlineData("lipstick", "liquid", ProductCategory.Lips, "Liquid lipstick")]
    [InlineData("lipstick", "lip_gloss", ProductCategory.Lips, "Lip gloss")]
    [InlineData("lipstick", "lip_stain", ProductCategory.Lips, "Lip tint")]
    [InlineData("mascara", "", ProductCategory.Eyes, "Mascara")]
    [InlineData("nail_polish", null, ProductCategory.Nails, "Nail polish")]
    [InlineData("something_new", null, null, "Something new")]
    [InlineData(null, null, null, null)]
    public void The_category_and_type_come_from_the_type_and_category(string? productType, string? itsCategory, ProductCategory? category, string? type)
    {
        var reply = MakeupApiProducts.ToReply(new MakeupApiProduct { Name = "Something", ProductType = productType, Category = itsCategory })!;

        reply.Category.Should().Be(category);
        reply.Type.Should().Be(type);
    }

    [Theory]
    [InlineData("Camera Ready CC Cream", "CC cream")]
    [InlineData("Camera Ready BB Water SPF 30", "BB cream")]
    public void The_name_tells_BB_and_CC_creams_apart(string name, string expected) =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = name, ProductType = "foundation", Category = "bb_cc" })!.Type.Should().Be(expected);

    [Theory]
    [InlineData("Lippie Pencil", "Lippie Pencil")]
    [InlineData("\n                            Mineral\n                            ", "Mineral")]
    [InlineData("Redness Solutions Makeup<BR>Broad Spectrum SPF 15<BR>With Probiotic Technology", "Redness Solutions Makeup Broad Spectrum SPF 15 With Probiotic Technology")]
    [InlineData("Even Better&trade; Compact Makeup", "Even Better™ Compact Makeup")]
    [InlineData("Multi Purpose Powder - Blush & Eye", "Multi Purpose Powder - Blush & Eye")]
    public void The_name_is_readable(string name, string expected) =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = name })!.Name.Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<BR>")]
    public void Without_a_name_it_is_no_use(string? name) =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = name, Brand = "nyx" }).Should().BeNull();

    [Theory]
    [InlineData("nyx", "NYX Professional Makeup")]
    [InlineData("l'oreal", "L'Oréal Paris")]
    [InlineData("e.l.f.", "e.l.f. Cosmetics")]
    [InlineData("maybelline", "Maybelline")]
    [InlineData("burt's bees", "Burt's Bees")]
    [InlineData("dr. hauschka", "Dr. Hauschka")]
    [InlineData(null, null)]
    public void The_brand_gets_its_capitals(string? brand, string? expected) =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = "Something", Brand = brand })!.Brand.Should().Be(expected);

    [Fact]
    public void Only_labels_that_say_something_about_the_product_are_kept() =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = "Something", Tags = ["Canadian", "Gluten Free", "cruelty free", "purpicks", "Vegan"] })!
            .Labels.Should().Equal("Gluten-free", "Cruelty-free", "Vegan");

    [Theory]
    [InlineData("//s3.example.com/original/data?1514082787", "https://s3.example.com/original/data?1514082787")]
    [InlineData("https://s3.example.com/original.png", "https://s3.example.com/original.png")]
    [InlineData("http://s3.example.com/original.png", null)]
    [InlineData("/images/original/missing.png", null)]
    [InlineData(null, null)]
    public void The_picture_has_a_full_address(string? url, string? expected) =>
        MakeupApiProducts.ToReply(new MakeupApiProduct { Name = "Something", FeaturedImage = url })!.ThumbnailUrl.Should().Be(expected);

    [Fact]
    public void Texts_that_are_too_long_are_cut_off()
    {
        var tooLong = new string('x', 300);

        var reply = MakeupApiProducts.ToReply(new MakeupApiProduct { Name = tooLong, Brand = tooLong, ProductType = tooLong })!;

        reply.Name.Should().HaveLength(CollectionItemLimits.MaxNameLength);
        new[] { reply.Brand, reply.Type }.Should().OnlyContain(text => text!.Length == CollectionItemLimits.MaxShortTextLength);
    }

    [Fact]
    public void Details_of_another_type_than_expected_are_not_known()
    {
        using var reply = JsonDocument.Parse("""
            [
              { "name": "Lippie Pencil", "brand": 1, "product_type": ["lip_liner"], "category": null, "tag_list": [null, 1, "Vegan"], "api_featured_image": {} },
              "not a product"
            ]
            """);

        MakeupApiProduct.ReadAll(reply.RootElement).Should().BeEquivalentTo(
            [new MakeupApiProduct { Name = "Lippie Pencil", Tags = ["Vegan"] }, new MakeupApiProduct()]);
    }
}
