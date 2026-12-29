using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for adding or editing a tool (same rules as the domain).</summary>
public sealed class ToolFormModel
{
    [Required(ErrorMessage = "Enter a name."), StringLength(CollectionItemLimits.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    public ToolType Type { get; set; } = ToolType.Brush;

    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Brand { get; set; }

    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Model { get; set; }

    /// <summary>Colour or special edition, e.g. "Rose gold".</summary>
    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Colour { get; set; }

    [Range(1, CollectionItemLimits.MaxQuantity)]
    public int Quantity { get; set; } = 1;

    public CollectionStatus Status { get; set; } = CollectionStatus.Owned;
    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    public DateTime? PurchaseDate { get; set; }

    /// <summary>What it normally costs in the shop, for all of them together. Also known for what is still wished for.</summary>
    public decimal? RetailPrice { get; set; }

    public decimal? PurchasePrice { get; set; }

    /// <summary>Bought new, got as a gift or secondhand; empty when unknown.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; set; }

    /// <summary>When it was added, in UTC, to show it: the server decides that. Empty when it is not known.</summary>
    public DateTime? AddedAt { get; init; }

    [StringLength(CollectionItemLimits.MaxNotesLength)]
    public string? Notes { get; set; }

    [Url(ErrorMessage = "Enter a full http(s) URL."), StringLength(CollectionItemLimits.MaxUrlLength)]
    public string? ThumbnailUrl { get; set; }

    public static ToolFormModel From(GetMyToolsResponse tool) => new()
    {
        Name = tool.Name,
        Type = tool.Type,
        Brand = tool.Brand,
        Model = tool.Model,
        Colour = tool.Colour,
        Quantity = tool.Quantity,
        Status = tool.Status,
        Condition = tool.Condition,
        PurchaseDate = tool.PurchaseDate?.ToDateTime(TimeOnly.MinValue),
        RetailPrice = tool.RetailPrice,
        PurchasePrice = tool.PurchasePrice,
        PurchaseOrigin = tool.PurchaseOrigin,
        AddedAt = tool.AddedAt,
        Notes = tool.Notes,
        ThumbnailUrl = tool.ThumbnailUrl
    };

    public AddToolRequest ToAddRequest() => new()
    {
        Name = Name,
        Type = Type,
        Brand = Brand,
        Model = Model,
        Colour = Colour,
        Quantity = Quantity,
        Status = Status,
        Condition = Condition,
        PurchaseDate = PurchaseDateOrNull,
        RetailPrice = RetailPrice,
        PurchasePrice = PurchasePriceOrNull,
        PurchaseOrigin = PurchaseOriginOrNull,
        Notes = Notes,
        ThumbnailUrl = ThumbnailUrl
    };

    public UpdateToolRequest ToUpdateRequest() => new()
    {
        Name = Name,
        Type = Type,
        Brand = Brand,
        Model = Model,
        Colour = Colour,
        Quantity = Quantity,
        Status = Status,
        Condition = Condition,
        PurchaseDate = PurchaseDateOrNull,
        RetailPrice = RetailPrice,
        PurchasePrice = PurchasePriceOrNull,
        PurchaseOrigin = PurchaseOriginOrNull,
        Notes = Notes,
        ThumbnailUrl = ThumbnailUrl
    };

    /// <summary>What was filled in, but is left out when it is saved: a tool on the wishlist can't have it.</summary>
    public IReadOnlyList<string> Removed => Status == CollectionStatus.Owned
        ? []
        : new (string Name, bool IsFilledIn)[]
            {
                ("price paid", PurchasePrice is not null),
                ("purchase date", PurchaseDate is not null),
                ("how you got it", PurchaseOrigin is not null)
            }
            .Where(detail => detail.IsFilledIn).Select(detail => detail.Name).ToList();

    /// <summary>Wishlist items have not been bought yet, so their purchase details are left out.</summary>
    private DateOnly? PurchaseDateOrNull =>
        Status == CollectionStatus.Owned && PurchaseDate is { } date ? DateOnly.FromDateTime(date) : null;

    private decimal? PurchasePriceOrNull => Status == CollectionStatus.Owned ? PurchasePrice : null;

    private PurchaseOrigin? PurchaseOriginOrNull => Status == CollectionStatus.Owned ? PurchaseOrigin : null;
}
