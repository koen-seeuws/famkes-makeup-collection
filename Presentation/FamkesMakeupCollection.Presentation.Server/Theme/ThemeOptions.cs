namespace FamkesMakeupCollection.Presentation.Server.Theme;

/// <summary>Where one's own pictures for the look of the app are.</summary>
public sealed class ThemeOptions
{
    public const string SectionName = "Theme";

    /// <summary>
    /// The folder. It doesn't have to exist: the built-in pictures are shown then. A relative path starts at the app's
    /// working directory.
    /// </summary>
    public string? PicturesPath { get; set; }
}
