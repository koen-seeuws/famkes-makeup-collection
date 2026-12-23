namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>A picture chosen in an item's form, which is only added to the item once that is saved.</summary>
/// <param name="Name">The name of its file.</param>
/// <param name="Content">The picture itself, already made smaller.</param>
/// <param name="Url">Shows the picture in this browser, for as long as the item's form is open.</param>
public sealed record NewPicture(string Name, byte[] Content, string Url);
