namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>A picture from another website, not added to an item yet.</summary>
/// <param name="Name">What to call it in messages: the file name in its URL.</param>
public sealed record DownloadedPicture(string Name, byte[] Content, string ContentType);
