using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class SearchTextTests
{
    [Theory]
    [InlineData("Lancôme", "lancome")]
    [InlineData("Lancome", "LANCÔME")]
    [InlineData("L'Oréal Paris", "loreal")]
    [InlineData("L’Oréal Paris", "l'oreal")] // Another kind of apostrophe.
    [InlineData("e.l.f. Cosmetics", "elf")]
    [InlineData("La Roche-Posay", "roche posay")]
    [InlineData("04 Rosewood", " rosewood ")]
    [InlineData("Crème brûlée", "creme bru")]
    [InlineData("Rosalie & Finch", "&")]
    [InlineData("SPF 50+", "50+")]
    [InlineData("Anything", "")]
    [InlineData("Anything", "  ")]
    [InlineData(null, null)]
    public void Text_is_found_the_way_people_type_it(string? text, string? search) => SearchText.Contains(text, search).Should().BeTrue();

    [Theory]
    [InlineData("Lancôme", "lancaster")]
    [InlineData("Rose", "Rosewood")]
    [InlineData("Rose Atelier", "&")]
    [InlineData("", "rose")]
    [InlineData(null, "rose")]
    public void Other_text_is_not(string? text, string search) => SearchText.Contains(text, search).Should().BeFalse();

    [Theory]
    [InlineData("rosalie lipstick", true)] // Each word in another detail...
    [InlineData("lipstick  ROSALIE", true)] // ...in any order.
    [InlineData("cherry", true)]
    [InlineData("rosalie & finch", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("rosalie foundation", false)]
    public void Every_word_is_found_in_one_of_the_texts(string? search, bool expected) =>
        SearchText.ContainsWords(["Velvet Hour", "Rosalie & Finch", "Lipstick", null, "11 Black Cherry"], search).Should().Be(expected);

    [Theory]
    [InlineData("Lancôme", " lancome ", true)]
    [InlineData("L'Oréal Paris", "loreal  paris", true)]
    [InlineData("Rose", "Rosewood", false)]
    [InlineData("Rose", null, false)]
    [InlineData(null, null, true)]
    public void Names_are_the_same_whatever_the_case_accents_and_punctuation(string? name, string? other, bool expected) =>
        SearchText.AreSame(name, other).Should().Be(expected);
}
