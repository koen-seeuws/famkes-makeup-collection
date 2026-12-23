using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class KnownBrandsTests
{
    [Fact]
    public void Well_known_brands_are_sorted_and_different_brands()
    {
        KnownBrands.All.Should().NotBeEmpty().And.OnlyContain(name => name == name.Trim() && name.Length > 0 && name.Length <= CollectionItemLimits.MaxShortTextLength);
        foreach (var brand in KnownBrands.All)
            KnownBrands.All.Where(other => SearchText.AreSame(brand, other)).Should().Equal(brand);
    }

    [Theory]
    [InlineData("loreal paris", "L'Oréal Paris")]
    [InlineData(" LANCOME ", "Lancôme")]
    [InlineData("elf cosmetics", "e.l.f. Cosmetics")]
    [InlineData("Dolce and Gabbana", "Dolce and Gabbana")]
    [InlineData("  My Own Brand ", "My Own Brand")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void The_spelling_of_a_well_known_brand_is_fixed(string? brand, string expected) =>
        KnownBrands.Normalize([], brand).Should().Be(expected);

    [Fact]
    public void The_spelling_that_is_already_used_wins()
    {
        KnownBrands.Normalize(["Rose Atelier", "Loreal Paris"], "l'oréal paris").Should().Be("Loreal Paris");
        KnownBrands.Normalize(["Rose Atelier"], "rose-atelier").Should().Be("Rose Atelier");
    }

    [Fact]
    public void Brands_that_are_already_used_are_suggested_first()
    {
        KnownBrands.Suggest(["Zazou", "chanel", "Aurora", " "], null).Should()
            .Equal(["Aurora", "chanel", "Zazou", .. KnownBrands.All.Where(name => name != "Chanel")]);

        KnownBrands.Suggest(["Lash Atelier"], "la").Should().StartWith("Lash Atelier").And.Contain("Lancôme").And.NotContain("Dior");
        KnownBrands.Suggest([], "loreal").Should().Equal("L'Oréal Paris");
        KnownBrands.Suggest([], "nothing like it").Should().BeEmpty();
    }
}
