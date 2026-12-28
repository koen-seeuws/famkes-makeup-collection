using System.Globalization;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class ItemNameTests
{
    [Theory]
    [InlineData("iPhone case", "IPhone Case")]
    [InlineData("ultra-matte lipstick", "Ultra-matte Lipstick")]
    [InlineData("SPF 30ml", "SPF 30ml")]
    [InlineData("édition d'or", "Édition D'or")]
    [InlineData("the  one\twith\u00a0spaces ", "The  One\tWith\u00a0Spaces ")]
    [InlineData(" a", " A")]
    [InlineData("(the) \"best\" of", "(the) \"best\" Of")]
    [InlineData("ß ŉ 😀 x", "ß ŉ 😀 X")]
    [InlineData("Already Has Them", "Already Has Them")]
    [InlineData("", "")]
    public void Every_letter_at_the_start_or_after_a_space_becomes_a_capital_and_nothing_else(string name, string expected) =>
        ItemName.Capitalise(name).Should().Be(expected);

    [Fact]
    public void Capitals_are_the_same_in_every_language()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            // In Turkish, the capital of an i keeps its dot.
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            ItemName.Capitalise("iris in istanbul").Should().Be("Iris In Istanbul");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
