namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// Icons for the kinds of makeup and tools that Material has no fitting one for. Drawn to go with its outlined icons: 24 by 24,
/// rounded lines of 2 wide, in the colour of the text around them.
/// </summary>
public static class MakeupIcons
{
    /// <summary>A lipstick, twisted up.</summary>
    public static readonly string Lipstick = Lines("M7 14h10v6a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1zM9 14v-4h6v4M10 10V6.5C10 4.5 11.5 3 14 3v7");

    /// <summary>A bottle of nail polish with a tall cap.</summary>
    public static readonly string NailPolish = Lines("M10 10V4a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1v6M9 10h6c2 1 3 2.7 3 4.8V19a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2v-4.2C6 12.7 7 11 9 10z");

    /// <summary>A comb.</summary>
    public static readonly string Comb = Lines("M3 11V8a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v3zM4 11v7M8 11v7M12 11v7M16 11v7M20 11v7");

    /// <summary>A brow above a closed eye.</summary>
    public static readonly string Brow = Lines("M3 10.5C6.5 5 14 4 21 8M5 15c3.5 3.3 10.5 3.3 14 0M7.5 17.3l-1 2.2M12 18v2.5M16.5 17.3l1 2.2");

    /// <summary>A bottle with a pump.</summary>
    public static readonly string PumpBottle = Lines("M7 12h10v7a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2zM10 12V8h4v4M12 8V4M15 4H9.5A2.5 2.5 0 0 0 7 6.5");

    /// <summary>A smiling face with blush on its cheeks.</summary>
    public static readonly string Blush = Lines("M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0zM10 16.5c1.2.8 2.8.8 4 0M9 9v.5M15 9v.5")
        + Dots((7.5, 13.5, 1.6), (16.5, 13.5, 1.6));

    /// <summary>A leaf.</summary>
    public static readonly string Leaf = Lines("M7 17.5C2 10 9 4 20 4c.5 11-6 17-13 13.5zM4 21c1.5-5 4.5-8.5 9-11");

    /// <summary>A hand mirror.</summary>
    public static readonly string HandMirror = Lines("M18 9A6 6 0 1 1 6 9a6 6 0 0 1 12 0zM12 15v6M10 21h4M9.5 9A2.5 2.5 0 0 1 12 6.5");

    /// <summary>An eyelash curler: the clamp above, the grips below.</summary>
    public static readonly string LashCurler = Lines("M4 3v3c2.5 3.7 13.5 3.7 16 0V3M4 3c2.5 3.7 13.5 3.7 16 0M9.5 8.5l4.7 7.7M14.5 8.5l-4.7 7.7M10.5 18.5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0zM18.5 18.5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0z");

    /// <summary>A blending sponge.</summary>
    public static readonly string Sponge = Lines("M12 3c1.7 0 2.4 1.6 2.9 3.2C15.5 8 19 10 19 14a7 7 0 0 1-14 0c0-4 3.5-6 4.1-7.8C9.6 4.6 10.3 3 12 3z")
        + Dots((9.5, 13.5, 1.1), (13, 11.5, 1.1), (13.5, 16, 1.1));

    /// <summary>A makeup bag with a zip.</summary>
    public static readonly string MakeupBag = Lines("M7 6h10a2 2 0 0 1 2 1.6l2 9.9A2 2 0 0 1 19 20H5a2 2 0 0 1-2-2.5l2-9.9A2 2 0 0 1 7 6zM4.5 10.5h15M8.5 10.5V14");

    private static string Lines(string path) =>
        $"<path fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" d=\"{path}\"/>";

    private static string Dots(params (double X, double Y, double Radius)[] dots) =>
        string.Concat(dots.Select(dot => FormattableString.Invariant($"<circle cx=\"{dot.X}\" cy=\"{dot.Y}\" r=\"{dot.Radius}\"/>")));
}
