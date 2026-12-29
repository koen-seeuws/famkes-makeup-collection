namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>How the names of items are written, whatever kind of item it is.</summary>
public static class ItemName
{
    /// <summary>
    /// Makes the first letter and every letter after a space a capital, and leaves everything else as it is: "iPhone case"
    /// becomes "IPhone Case", but "spider-man" becomes "Spider-man". The length stays the same.
    /// </summary>
    public static string Capitalise(string name) => string.Create(name.Length, name, (letters, original) =>
    {
        for (var i = 0; i < letters.Length; i++)
            letters[i] = i == 0 || char.IsWhiteSpace(original[i - 1]) ? char.ToUpperInvariant(original[i]) : original[i];
    });
}
