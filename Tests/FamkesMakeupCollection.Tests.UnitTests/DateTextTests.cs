using System.Globalization;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Reading a date that somebody typed.</summary>
public class DateTextTests
{
    [Theory]
    [InlineData("15/03/2026")]
    [InlineData("15/3/26")]
    [InlineData("15-3-2026")]
    [InlineData("15.03.2026")]
    [InlineData(" 15 3 2026 ")]
    [InlineData("15032026")]
    [InlineData("150326")]
    [InlineData("2026-03-15")]
    public void A_date_is_read_the_way_people_type_it(string text)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-BE");

        DateText.TryParse(text, out var date).Should().BeTrue();
        date.Should().Be(new DateTime(2026, 3, 15));
    }

    [Theory]
    [InlineData("en-BE", 4, "dd/mm/yyyy")]
    [InlineData("en-US", 3, "m/d/yyyy")]
    public void The_culture_tells_whether_the_day_or_the_month_comes_first(string culture, int expectedMonth, string example)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        DateText.TryParse("03/04/2026", out var date).Should().BeTrue();
        date!.Value.Month.Should().Be(expectedMonth);
        DateText.Example.Should().Be(example);
        DateText.TryParse(DateText.Format(date), out var again).Should().BeTrue();
        again.Should().Be(date);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void No_text_is_no_date(string? text)
    {
        DateText.TryParse(text, out var date).Should().BeTrue();
        date.Should().BeNull();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("31/02/2026")]
    [InlineData("15/13/2026")]
    [InlineData("15/03")]
    [InlineData("2026")]
    public void Anything_else_is_not_guessed_at(string text)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-BE");

        DateText.TryParse(text, out _).Should().BeFalse();
    }
}
