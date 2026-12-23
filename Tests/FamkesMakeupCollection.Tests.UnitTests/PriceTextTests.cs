using System.Globalization;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Reading a price that somebody typed. Which culture the app has doesn't matter.</summary>
public class PriceTextTests
{
    public static TheoryData<string, double> Prices => new()
    {
        { "22,95", 22.95 },
        { "22.95", 22.95 },
        { "22", 22 },
        { "22,", 22 },
        { "22,5", 22.5 },
        { ",50", 0.5 },
        { "0", 0 },
        { "0,99", 0.99 },
        { " € 22,95 ", 22.95 },
        { "22,95 €", 22.95 },
        { "1250", 1250 },
        { "1.250", 1250 },
        { "1,250", 1250 },
        { "1 250,50", 1250.5 },
        { "1.250,50", 1250.5 },
        { "1,250.50", 1250.5 },
        { "1.250.000", 1250000 }
    };

    [Theory]
    [MemberData(nameof(Prices))]
    public void A_price_is_read_the_way_people_type_it(string text, double expected)
    {
        foreach (var culture in new[] { "en-BE", "en-US", "" })
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            PriceText.TryParse(text, out var price).Should().BeTrue();
            price.Should().Be((decimal)expected);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("€")]
    public void No_text_is_no_price(string? text)
    {
        PriceText.TryParse(text, out var price).Should().BeTrue();
        price.Should().BeNull();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("about 20")]
    [InlineData("-5")]
    [InlineData(",")]
    [InlineData("0.999")] // Neither thousands nor cents.
    [InlineData("1,2345")]
    [InlineData("12.34.56")]
    [InlineData("1.250.50")]
    [InlineData("99999999999999999999999999999999")]
    public void Anything_else_is_not_guessed_at(string text) => PriceText.TryParse(text, out _).Should().BeFalse();

    [Fact]
    public void A_price_is_shown_with_two_decimals_and_can_be_read_again()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-BE");

        PriceText.Format(49m).Should().Be("49,00");
        PriceText.Format(1250.5m).Should().Be("1250,50");
        PriceText.Format(null).Should().BeEmpty();
        PriceText.TryParse(PriceText.Format(1250.5m), out var price).Should().BeTrue();
        price.Should().Be(1250.5m);
    }
}
