using System.Globalization;
using MudBlazor;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Human-friendly labels, descriptions and icons for the domain vocabulary.</summary>
public static class DisplayNames
{
    // ---- Categories ----

    public static string ToDisplayName(this ProductCategory category) => category switch
    {
        ProductCategory.Face => "Face",
        ProductCategory.Cheeks => "Cheeks",
        ProductCategory.Eyes => "Eyes",
        ProductCategory.Brows => "Brows",
        ProductCategory.Lips => "Lips",
        ProductCategory.Nails => "Nails",
        ProductCategory.Skincare => "Skincare",
        ProductCategory.SunCare => "Sun care",
        ProductCategory.Body => "Body",
        ProductCategory.Hair => "Hair",
        ProductCategory.Fragrance => "Fragrance",
        _ => "Other"
    };

    public static string ToDescription(this ProductCategory category) => category switch
    {
        ProductCategory.Face => "Foundation, concealer, powder, primer, setting spray",
        ProductCategory.Cheeks => "Blush, bronzer, highlighter, contour",
        ProductCategory.Eyes => "Eyeshadow, eyeliner, mascara, lashes",
        ProductCategory.Brows => "Brow pencil, gel, pomade",
        ProductCategory.Lips => "Lipstick, gloss, liner, balm, tint",
        ProductCategory.Nails => "Nail polish, base and top coat, nail care",
        ProductCategory.Skincare => "Cleanser, serum, moisturiser, mask",
        ProductCategory.SunCare => "Sunscreen, after sun, self tan",
        ProductCategory.Body => "Body lotion, scrub, bath and shower",
        ProductCategory.Hair => "Shampoo, styling, hair colour",
        ProductCategory.Fragrance => "Perfume, body mist",
        _ => "A mixed palette or gift set, and anything else"
    };

    /// <summary>An icon for each category, for tags and placeholder thumbnails.</summary>
    public static string ToIcon(this ProductCategory category) => category switch
    {
        ProductCategory.Face => Icons.Material.Outlined.Face,
        ProductCategory.Cheeks => MakeupIcons.Blush,
        ProductCategory.Eyes => Icons.Material.Outlined.Visibility,
        ProductCategory.Brows => MakeupIcons.Brow,
        ProductCategory.Lips => MakeupIcons.Lipstick,
        ProductCategory.Nails => MakeupIcons.NailPolish,
        ProductCategory.Skincare => Icons.Material.Outlined.Spa,
        ProductCategory.SunCare => Icons.Material.Outlined.WbSunny,
        ProductCategory.Body => MakeupIcons.PumpBottle,
        ProductCategory.Hair => MakeupIcons.Comb,
        ProductCategory.Fragrance => Icons.Material.Outlined.LocalFlorist,
        _ => Icons.Material.Outlined.Palette
    };

    // ---- Finishes ----

    public static string ToDisplayName(this ProductFinish finish) => finish switch
    {
        ProductFinish.Matte => "Matte",
        ProductFinish.Satin => "Satin",
        ProductFinish.Natural => "Natural",
        ProductFinish.Dewy => "Dewy",
        ProductFinish.Glossy => "Glossy",
        ProductFinish.Shimmer => "Shimmer",
        ProductFinish.Metallic => "Metallic",
        _ => "Glitter"
    };

    public static string ToDescription(this ProductFinish finish) => finish switch
    {
        ProductFinish.Matte => "No shine at all",
        ProductFinish.Satin => "A soft sheen",
        ProductFinish.Natural => "Like bare skin",
        ProductFinish.Dewy => "Fresh, with a glow",
        ProductFinish.Glossy => "Wet-looking shine",
        ProductFinish.Shimmer => "Fine, soft sparkle",
        ProductFinish.Metallic => "Shines like foil",
        _ => "Sparkles you can see one by one"
    };

    public static string ToIcon(this ProductFinish finish) => finish switch
    {
        ProductFinish.Matte => Icons.Material.Outlined.Circle,
        ProductFinish.Satin => Icons.Material.Outlined.Gradient,
        ProductFinish.Natural => MakeupIcons.Leaf,
        ProductFinish.Dewy => Icons.Material.Outlined.WaterDrop,
        ProductFinish.Glossy => Icons.Material.Outlined.LightMode,
        ProductFinish.Shimmer => Icons.Material.Outlined.AutoAwesome,
        ProductFinish.Metallic => Icons.Material.Outlined.Diamond,
        _ => Icons.Material.Outlined.Grain
    };

    // ---- Usage status ----

    public static string ToDisplayName(this UsageStatus status) => status switch
    {
        UsageStatus.Unopened => "Unopened",
        UsageStatus.InUse => "In use",
        UsageStatus.Finished => "Finished",
        _ => "Decluttered"
    };

    public static string ToDescription(this UsageStatus status) => status switch
    {
        UsageStatus.Unopened => "Still new: a backup, or saved for later",
        UsageStatus.InUse => "Opened, and used now and then",
        UsageStatus.Finished => "Used up",
        _ => "Given away, sold or thrown out before it was empty"
    };

    /// <summary>An icon for each usage status, for tags and filters.</summary>
    public static string ToIcon(this UsageStatus status) => status switch
    {
        UsageStatus.Unopened => Icons.Material.Outlined.Inventory2,
        UsageStatus.InUse => Icons.Material.Outlined.Opacity,
        UsageStatus.Finished => Icons.Material.Outlined.CheckCircle,
        _ => Icons.Material.Outlined.VolunteerActivism
    };

    // ---- Kinds of tools ----

    public static string ToDisplayName(this ToolType type) => type switch
    {
        ToolType.Brush => "Brush",
        ToolType.SpongeOrPuff => "Sponge or puff",
        ToolType.LashCurler => "Lash curler",
        ToolType.TweezersOrScissors => "Tweezers or scissors",
        ToolType.Mirror => "Mirror",
        ToolType.Cleaner => "Cleaner",
        ToolType.Storage => "Storage",
        ToolType.Device => "Device",
        _ => "Other"
    };

    public static string ToDescription(this ToolType type) => type switch
    {
        ToolType.Brush => "For face, eyes, lips or brows, also a set of them",
        ToolType.SpongeOrPuff => "A blending sponge, powder puff or other soft applicator",
        ToolType.LashCurler => "An eyelash curler, or its spare pads",
        ToolType.TweezersOrScissors => "Also a sharpener or nail file",
        ToolType.Mirror => "A hand, table or lighted mirror",
        ToolType.Cleaner => "Brush soap, a cleaning mat, a drying rack",
        ToolType.Storage => "A bag, organiser, drawer or empty palette",
        ToolType.Device => "Anything with a plug or battery, such as a nail lamp",
        _ => "Anything else"
    };

    /// <summary>An icon for each kind of tool, for tags and placeholder thumbnails.</summary>
    public static string ToIcon(this ToolType type) => type switch
    {
        ToolType.Brush => Icons.Material.Outlined.Brush,
        ToolType.SpongeOrPuff => MakeupIcons.Sponge,
        ToolType.LashCurler => MakeupIcons.LashCurler,
        ToolType.TweezersOrScissors => Icons.Material.Outlined.ContentCut,
        ToolType.Mirror => MakeupIcons.HandMirror,
        ToolType.Cleaner => Icons.Material.Outlined.Soap,
        ToolType.Storage => MakeupIcons.MakeupBag,
        ToolType.Device => Icons.Material.Outlined.Power,
        _ => Icons.Material.Outlined.Category
    };

    // ---- Condition of tools ----

    public static string ToDisplayName(this ItemCondition condition) => condition switch
    {
        ItemCondition.New => "New",
        ItemCondition.Good => "Good",
        ItemCondition.Worn => "Worn",
        _ => "Needs replacing"
    };

    public static string ToDescription(this ItemCondition condition) => condition switch
    {
        ItemCondition.New => "Not used yet",
        ItemCondition.Good => "Used, and works as it should",
        ItemCondition.Worn => "Shows its age, but still does the job",
        _ => "Sheds, tears or no longer comes clean"
    };

    public static string ToIcon(this ItemCondition condition) => condition switch
    {
        ItemCondition.New => Icons.Material.Outlined.AutoAwesome,
        ItemCondition.Good => Icons.Material.Outlined.ThumbUp,
        ItemCondition.Worn => Icons.Material.Outlined.HourglassBottom,
        _ => Icons.Material.Outlined.Autorenew
    };

    // ---- Owned or wished for, and how it was come by ----

    public static string ToDisplayName(this CollectionStatus status) => status switch
    {
        CollectionStatus.Owned => "Owned",
        _ => "Wishlist"
    };

    public static string ToDescription(this CollectionStatus status) => status switch
    {
        CollectionStatus.Owned => "In the collection",
        _ => "Still wanted"
    };

    public static string ToIcon(this CollectionStatus status) => status switch
    {
        CollectionStatus.Owned => Icons.Material.Filled.CheckCircle,
        _ => Icons.Material.Filled.Favorite
    };

    public static string ToDisplayName(this PurchaseOrigin origin) => origin switch
    {
        PurchaseOrigin.New => "New",
        PurchaseOrigin.Gift => "Gift",
        _ => "Secondhand"
    };

    public static string ToDescription(this PurchaseOrigin origin) => origin switch
    {
        PurchaseOrigin.New => "Bought new, from a shop",
        PurchaseOrigin.Gift => "Got as a present, or as a free sample",
        _ => "Bought or taken over from somebody else"
    };

    public static string ToIcon(this PurchaseOrigin origin) => origin switch
    {
        PurchaseOrigin.New => Icons.Material.Outlined.ShoppingBag,
        PurchaseOrigin.Gift => Icons.Material.Outlined.CardGiftcard,
        _ => Icons.Material.Outlined.Recycling
    };

    // ---- Sharing ----

    /// <summary>What somebody with this role can do, after "They can" or "You can".</summary>
    public static string ToDisplayName(this CollectionRole role) => role switch
    {
        CollectionRole.Viewer => "Look",
        CollectionRole.Editor => "Look and edit",
        _ => "Do everything"
    };

    public static string ToDescription(this CollectionRole role) => role switch
    {
        CollectionRole.Viewer => "They see everything except prices and notes, and can't change anything.",
        CollectionRole.Editor => "They also see prices and notes, and can add, change and delete everything in it.",
        _ => "It is their collection."
    };

    public static string ToIcon(this CollectionRole role) => role switch
    {
        CollectionRole.Viewer => Icons.Material.Outlined.Visibility,
        CollectionRole.Editor => Icons.Material.Outlined.Edit,
        _ => Icons.Material.Outlined.Person
    };

    // ---- Any of the enums above, for the generic EnumSelect ----

    public static string Of<TEnum>(TEnum value) where TEnum : struct, Enum => value switch
    {
        ProductCategory c => c.ToDisplayName(),
        ProductFinish f => f.ToDisplayName(),
        UsageStatus s => s.ToDisplayName(),
        ToolType t => t.ToDisplayName(),
        ItemCondition c => c.ToDisplayName(),
        CollectionStatus s => s.ToDisplayName(),
        PurchaseOrigin o => o.ToDisplayName(),
        CollectionRole r => r.ToDisplayName(),
        _ => value.ToString()
    };

    public static string? DescriptionOf<TEnum>(TEnum value) where TEnum : struct, Enum => value switch
    {
        ProductCategory c => c.ToDescription(),
        ProductFinish f => f.ToDescription(),
        UsageStatus s => s.ToDescription(),
        ToolType t => t.ToDescription(),
        ItemCondition c => c.ToDescription(),
        CollectionStatus s => s.ToDescription(),
        PurchaseOrigin o => o.ToDescription(),
        CollectionRole r => r.ToDescription(),
        _ => null
    };

    public static string? IconOf<TEnum>(TEnum value) where TEnum : struct, Enum => value switch
    {
        ProductCategory c => c.ToIcon(),
        ProductFinish f => f.ToIcon(),
        UsageStatus s => s.ToIcon(),
        ToolType t => t.ToIcon(),
        ItemCondition c => c.ToIcon(),
        CollectionStatus s => s.ToIcon(),
        PurchaseOrigin o => o.ToIcon(),
        CollectionRole r => r.ToIcon(),
        _ => null
    };

    // ---- Counts, amounts and dates ----

    /// <summary>"1 product", "3 products".</summary>
    public static string Products(int count) => Count(count, "product");

    /// <summary>"1 tool", "3 tools".</summary>
    public static string Tools(int count) => Count(count, "tool");

    /// <summary>"1 brand", "2,102 brands".</summary>
    public static string Count(int count, string singular) =>
        $"{count.ToString("N0", CultureInfo.CurrentCulture)} {(count == 1 ? singular : singular + "s")}";

    /// <summary>Formats an amount in the app's culture (see "Culture" in appsettings.json).</summary>
    public static string Money(decimal? amount) =>
        amount is null ? "–" : amount.Value.ToString("C", CultureInfo.CurrentCulture);

    public static string Date(DateOnly? date) =>
        date?.ToString("d", CultureInfo.CurrentCulture) ?? "–";
}
