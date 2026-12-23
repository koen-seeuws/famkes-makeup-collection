namespace FamkesMakeupCollection.Presentation.Contracts.Pictures;

/// <summary>A picture on another website.</summary>
public record DownloadPictureRequest
{
    /// <summary>The public URL of the picture itself, not of the page it is on.</summary>
    public required string Url { get; init; }
}
