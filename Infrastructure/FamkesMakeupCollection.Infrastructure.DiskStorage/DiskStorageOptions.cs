namespace FamkesMakeupCollection.Infrastructure.DiskStorage;

/// <summary>Where on disk the owners' own pictures are kept.</summary>
public sealed class DiskStorageOptions
{
    public const string SectionName = "PictureStorage:Disk";

    /// <summary>The folder, created when it does not exist yet. A relative path starts at the app's working directory.</summary>
    public string? Path { get; set; }
}
