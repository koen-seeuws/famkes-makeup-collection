using MudBlazor;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// The finishes every collection starts with, offered as suggestions once the user deleted them, and what they mean. A
/// finish that the user thought of has no description.
/// </summary>
public static class KnownFinishes
{
    private static readonly IReadOnlyList<(string Name, string Description, string Icon)> All =
    [
        ("Matte", "No shine at all", Icons.Material.Outlined.Circle),
        ("Soft matte", "Hardly any shine, not flat", Icons.Material.Outlined.Contrast),
        ("Velvet", "Matte, and soft to look at", Icons.Material.Outlined.BlurOn),
        ("Satin", "A soft sheen", Icons.Material.Outlined.Gradient),
        ("Natural", "Like bare skin", MakeupIcons.Leaf),
        ("Cream", "Smooth and full, with a little shine", Icons.Material.Outlined.Water),
        ("Sheer", "See-through, a hint of colour", Icons.Material.Outlined.Layers),
        ("Radiant", "Glows from within", Icons.Material.Outlined.WbSunny),
        ("Dewy", "Fresh, with a glow", Icons.Material.Outlined.WaterDrop),
        ("Glossy", "Wet-looking shine", Icons.Material.Outlined.LightMode),
        ("Pearl", "A pale, milky shimmer", Icons.Material.Outlined.Lens),
        ("Shimmer", "Fine, soft sparkle", Icons.Material.Outlined.AutoAwesome),
        ("Metallic", "Shines like foil", Icons.Material.Outlined.Diamond),
        ("Glitter", "Sparkles you can see one by one", Icons.Material.Outlined.Grain),
        ("Duochrome", "Shifts between two colours", Icons.Material.Outlined.Tonality),
        ("Holographic", "Reflects a whole rainbow", Icons.Material.Outlined.Looks)
    ];

    public static IReadOnlyList<string> Names { get; } = All.Select(finish => finish.Name).ToList();

    /// <summary>What it means. Empty for a finish of the user's own.</summary>
    public static string? DescriptionOf(string name) => Find(name)?.Description;

    public static string IconOf(string name) => Find(name)?.Icon ?? Icons.Material.Outlined.Flare;

    private static (string Name, string Description, string Icon)? Find(string name) =>
        All.Where(finish => string.Equals(finish.Name, name, StringComparison.OrdinalIgnoreCase))
            .Select(finish => ((string, string, string)?)finish)
            .FirstOrDefault();
}
