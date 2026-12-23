using System.Globalization;
using System.Text;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

/// <summary>A product with the words it can be found by: the ones in its name, brand and type.</summary>
internal sealed class SearchableProduct(SearchMakeupApiProductsQueryReply product)
{
    private readonly HashSet<string> _words = [.. WordsOf($"{product.Name} {product.Brand} {product.Type}")];

    public SearchMakeupApiProductsQueryReply Product => product;

    /// <summary>Whether all words are in it, also as a part of another word: "shadow" finds an eyeshadow.</summary>
    public bool Matches(IReadOnlyCollection<string> words) => words.All(word => _words.Any(own => own.Contains(word, StringComparison.Ordinal)));

    /// <summary>How many of the words are in it as a whole, so "elf" finds the brand before it finds "self".</summary>
    public int CountWholeWords(IReadOnlyCollection<string> words) => words.Count(_words.Contains);

    /// <summary>
    /// The words of a text, the way people type them: without capitals, accents and punctuation, so "loreal" is the same as
    /// "L'Oréal", and "elf" as "e.l.f.".
    /// </summary>
    public static IReadOnlyCollection<string> WordsOf(string text) =>
        text.Split([' ', '\t', '-', '/'], StringSplitOptions.RemoveEmptyEntries).Select(Simplify).Where(word => word.Length > 0).ToHashSet();

    private static string Simplify(string word)
    {
        var simple = new StringBuilder(word.Length);

        // Form D writes an accent as a character of its own, after the letter.
        foreach (var character in word.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(character))
                simple.Append(char.ToLower(character, CultureInfo.InvariantCulture));
        }

        return simple.ToString();
    }
}
