using System.Globalization;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Compares names the way people type them: "lancome" also finds "Lancôme", and "loreal" finds "L'Oréal".</summary>
public static class SearchText
{
    /// <summary>Whatever the case, accents, spaces and punctuation.</summary>
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols;

    /// <summary>For something typed without letters or digits, such as "&amp;", which would otherwise be in every text.</summary>
    private const CompareOptions OptionsForSymbols = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>Whether the text contains what was typed. Everything does as long as nothing is typed.</summary>
    public static bool Contains(string? text, string? search) =>
        string.IsNullOrWhiteSpace(search)
        || (text is not null && CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, search.Trim(),
            search.Any(char.IsLetterOrDigit) ? Options : OptionsForSymbols) >= 0);

    /// <summary>
    /// Whether every word that was typed is in one of the texts, so "rosalie lipstick" finds the lipsticks of a brand.
    /// </summary>
    public static bool ContainsWords(IReadOnlyCollection<string?> texts, string? search) =>
        (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .All(word => texts.Any(text => Contains(text, word)));

    /// <summary>Whether two names are the same.</summary>
    public static bool AreSame(string? name, string? other) =>
        CultureInfo.InvariantCulture.CompareInfo.Compare(name?.Trim(), other?.Trim(), Options) == 0;
}
