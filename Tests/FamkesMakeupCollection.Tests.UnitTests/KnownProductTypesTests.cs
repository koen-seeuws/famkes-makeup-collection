using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class KnownProductTypesTests
{
    public static TheoryData<ProductCategory> Categories => new(Enum.GetValues<ProductCategory>());

    [Theory]
    [MemberData(nameof(Categories))]
    public void Every_category_has_its_own_types(ProductCategory category)
    {
        var types = KnownProductTypes.For(category);

        types.Should().NotBeEmpty().And.OnlyHaveUniqueItems()
            .And.OnlyContain(type => type == type.Trim() && type.Length > 0 && type.Length <= CollectionItemLimits.MaxShortTextLength);
        if (category != ProductCategory.Other)
            types.Should().NotIntersectWith(KnownProductTypes.For(ProductCategory.Other), "a forgotten category gets those");
    }

    [Fact]
    public void A_type_belongs_to_one_category()
    {
        Enum.GetValues<ProductCategory>().SelectMany(KnownProductTypes.For).Should().OnlyHaveUniqueItems(type => type.ToUpperInvariant());

        foreach (var category in Enum.GetValues<ProductCategory>())
            KnownProductTypes.For(category).Select(KnownProductTypes.CategoryOf).Should().AllBeEquivalentTo(category);
    }

    [Theory]
    [InlineData(" lipstick ", ProductCategory.Lips)]
    [InlineData("MASCARA", ProductCategory.Eyes)]
    [InlineData("Gift set", ProductCategory.Other)]
    [InlineData("Lip", null)]
    [InlineData("Something else", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void The_category_follows_from_a_well_known_type(string? type, ProductCategory? expected) =>
        KnownProductTypes.CategoryOf(type).Should().Be(expected);

    [Theory]
    [InlineData("Lipsticks", "Lipstick")]
    [InlineData(" lip balms ", "Lip balm")]
    [InlineData("Mascara", "Mascara")]
    [InlineData("Eye shadows", "Eyeshadow")]
    [InlineData("False lashes", "False lashes")]
    [InlineData(" Sunscreen sprays ", "Sunscreen sprays")]
    public void A_well_known_type_is_recognised(string type, string expected) => KnownProductTypes.Normalize(type).Should().Be(expected);

    [Fact]
    public void Types_of_the_category_are_suggested()
    {
        KnownProductTypes.Suggest(ProductCategory.Lips, null).Should().Equal(KnownProductTypes.For(ProductCategory.Lips));
        KnownProductTypes.Suggest(ProductCategory.Lips, "stick").Should().Equal("Lipstick", "Liquid lipstick");
        KnownProductTypes.Suggest(ProductCategory.Nails, "stick").Should().BeEmpty();
        KnownProductTypes.Suggest(null, "stick").Should().Equal("Eyeshadow stick", "Lipstick", "Liquid lipstick");
    }

    [Fact]
    public void Known_labels_can_all_be_used_together_as_far_as_they_fit()
    {
        KnownLabels.All.Should().OnlyHaveUniqueItems(label => label.ToUpperInvariant())
            .And.OnlyContain(label => label == label.Trim() && label.Length > 0 && label.Length <= CollectionItemLimits.MaxShortTextLength);
        KnownLabels.All.Should().BeInAscendingOrder(StringComparer.InvariantCultureIgnoreCase);
    }
}
