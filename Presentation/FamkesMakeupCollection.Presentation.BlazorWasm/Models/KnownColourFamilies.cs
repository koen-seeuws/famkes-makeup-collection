namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// The colour families every collection starts with, offered as suggestions once the user deleted them, and what they look
/// like. Of one that the user thought of the colour is not known.
/// </summary>
public static class KnownColourFamilies
{
    private static readonly IReadOnlyList<(string Name, string Background)> All =
    [
        ("Red", "#C62828"),
        ("Pink", "#F06292"),
        ("Fuchsia", "#D81B78"),
        ("Purple", "#7B3FA0"),
        ("Plum", "#6A2C4F"),
        ("Burgundy", "#6D1A2D"),
        ("Berry", "#9C2752"),
        ("Coral", "#FF7F66"),
        ("Orange", "#F57C1F"),
        ("Peach", "#FFC1A1"),
        ("Nude", "#D9A98C"),
        ("Beige", "#E6D2B5"),
        ("Brown", "#7A4A2E"),
        ("Taupe", "#9A877A"),
        ("Bronze", "#A9713A"),
        ("Gold", "linear-gradient(135deg, #F3DC93, #BF953F)"),
        ("Silver", "linear-gradient(135deg, #F1F1F4, #A3A3AC)"),
        ("Yellow", "#F7D03C"),
        ("Green", "#4C8C4A"),
        ("Turquoise", "#2FB5AC"),
        ("Blue", "#2F62B5"),
        ("Grey", "#8C8C90"),
        ("Black", "#1E1B1C"),
        ("White", "#FFFFFF"),
        ("Clear", "linear-gradient(135deg, #FFFFFF 46%, #C9BDC2 46%, #C9BDC2 54%, #FFFFFF 54%)"),
        ("Multicolour", "conic-gradient(#E53935, #FDD835, #43A047, #1E88E5, #8E24AA, #E53935)")
    ];

    public static IReadOnlyList<string> Names { get; } = All.Select(family => family.Name).ToList();

    /// <summary>The CSS background that shows the colour. Empty for a colour family of the user's own.</summary>
    public static string? BackgroundOf(string name) =>
        All.FirstOrDefault(family => string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase)).Background;
}
