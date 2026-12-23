namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>One of the pictures of an item.</summary>
/// <param name="Key">The key of a picture the owner took. Empty for the one at the item's thumbnail URL.</param>
/// <param name="Url">Where the picture is loaded from.</param>
/// <param name="Source">Where it comes from, in a word.</param>
/// <param name="Name">What to call it in a sentence, e.g. "own picture 2".</param>
public sealed record ShownPicture(Guid? Key, string Url, string Source, string Name);
