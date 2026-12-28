using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for adding or editing a product (same rules as the domain).</summary>
public sealed class ProductFormModel
{
    [Required(ErrorMessage = "Enter a name."), StringLength(CollectionItemLimits.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a brand."), StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string Brand { get; set; } = string.Empty;

    /// <summary>What part of a routine it is for. Empty until one is chosen.</summary>
    [Required(ErrorMessage = "Choose a category.")]
    public ProductCategory? Category { get; set; }

    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Type { get; set; }

    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Line { get; set; }

    /// <summary>The colour family of the collection that it belongs to.</summary>
    public Guid? ColourFamilyKey { get; set; }

    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Shade { get; set; }

    /// <summary>The finish of the collection that it has.</summary>
    public Guid? FinishKey { get; set; }

    /// <summary>The limited edition or collaboration; empty for the regular range.</summary>
    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Edition { get; set; }

    public CollectionStatus Status { get; set; } = CollectionStatus.Owned;

    [Range(1, CollectionItemLimits.MaxQuantity)]
    public int Quantity { get; set; } = 1;

    /// <summary>How much is in it, e.g. "3.5 g".</summary>
    [StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string? Size { get; set; }

    [RegularExpression(BarcodeInput.Pattern, ErrorMessage = "This is not a barcode. Enter the 8 to 14 digits under the stripes.")]
    public string? Barcode { get; set; }

    /// <summary>The labels of the collection that it is marked with.</summary>
    public IReadOnlyCollection<Guid> LabelKeys { get; set; } = [];

    // ---- Use ----

    /// <summary>How far it is through its life; empty when not tracked.</summary>
    public UsageStatus? UsageStatus { get; set; }

    /// <summary>Whether the usage status was filled in for the user, so it goes away again when it doesn't apply.</summary>
    private bool _usageStatusIsSuggested;

    /// <summary>When it was opened; only kept while the usage status says it was.</summary>
    public DateTime? OpenedOn { get; set; }

    /// <summary>The number in the open jar symbol.</summary>
    [Range(1, CollectionItemLimits.MaxPeriodAfterOpeningMonths, ErrorMessage = "Enter between {1} and {2} months, or leave it empty.")]
    public int? PeriodAfterOpeningMonths { get; set; }

    /// <summary>The expiry date printed on it.</summary>
    public DateTime? ExpiresOn { get; set; }

    /// <summary>The day it is best used by, as far as the form tells now.</summary>
    public DateOnly? UseBy => ShelfLife.UseBy(OpenedOnOrNull, PeriodAfterOpeningMonths, ExpiresOnOrNull);

    // ---- Purchase ----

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

    /// <summary>The form for a product that is not in the collection or on the wishlist yet.</summary>
    public static ProductFormModel ForNew(CollectionStatus status)
    {
        var form = new ProductFormModel();
        form.ChangeStatus(status);
        return form;
    }

    /// <summary>
    /// Moves it to the collection or the wishlist. Most products are used right away, so one in the collection is in use
    /// unless the user says something else.
    /// </summary>
    public void ChangeStatus(CollectionStatus status)
    {
        Status = status;

        if (status == CollectionStatus.Owned && UsageStatus is null)
        {
            UsageStatus = Contracts.UsageStatus.InUse;
            _usageStatusIsSuggested = true;
        }
        else if (status == CollectionStatus.Wishlist && _usageStatusIsSuggested && UsageStatus == Contracts.UsageStatus.InUse)
        {
            UsageStatus = null;
        }
    }

    /// <summary>Fills in what a catalog knows about a product, and leaves the rest as it is.</summary>
    /// <param name="brands">The brands in the collection, whose spelling is kept.</param>
    /// <param name="labels">The labels of the collection. What the catalog says that is none of them is left out.</param>
    public void Prefill(CatalogProduct product, IEnumerable<string> brands, IEnumerable<GetMyLabelsResponse> labels)
    {
        Barcode = product.Barcode ?? Barcode;
        Name = product.Name;
        if (!string.IsNullOrWhiteSpace(product.Brand))
            Brand = KnownBrands.Normalize(brands, product.Brand);
        Category = product.Category ?? Category;
        if (!string.IsNullOrWhiteSpace(product.Type))
            Type = KnownProductTypes.Normalize(product.Type);
        Size = product.Size ?? Size;
        var knownLabels = labels.Where(label => product.Labels.Contains(label.Name, StringComparer.OrdinalIgnoreCase)).Select(label => label.Key).ToList();
        if (knownLabels.Count > 0)
            LabelKeys = knownLabels.Take(CollectionItemLimits.MaxLabels).ToList();
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths ?? PeriodAfterOpeningMonths;
        ThumbnailUrl = product.ThumbnailUrl ?? ThumbnailUrl;
    }

    public static ProductFormModel From(GetMyProductsResponse product) => new()
    {
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category,
        Type = product.Type,
        Line = product.Line,
        ColourFamilyKey = product.ColourFamily?.Key,
        Shade = product.Shade,
        FinishKey = product.Finish?.Key,
        Edition = product.Edition,
        Status = product.Status,
        Quantity = product.Quantity,
        Size = product.Size,
        Barcode = product.Barcode,
        LabelKeys = product.Labels.Select(label => label.Key).ToList(),
        UsageStatus = product.UsageStatus,
        OpenedOn = product.OpenedOn?.ToDateTime(TimeOnly.MinValue),
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        ExpiresOn = product.ExpiresOn?.ToDateTime(TimeOnly.MinValue),
        PurchaseDate = product.PurchaseDate?.ToDateTime(TimeOnly.MinValue),
        RetailPrice = product.RetailPrice,
        PurchasePrice = product.PurchasePrice,
        PurchaseOrigin = product.PurchaseOrigin,
        AddedAt = product.AddedAt,
        Notes = product.Notes,
        ThumbnailUrl = product.ThumbnailUrl
    };

    public AddProductRequest ToAddRequest() => new()
    {
        Name = Name,
        Brand = Brand,
        Category = CategoryOrOther,
        Type = Type,
        Line = Line,
        ColourFamilyKey = ColourFamilyKey,
        Shade = Shade,
        FinishKey = FinishKey,
        Edition = Edition,
        Status = Status,
        Quantity = Quantity,
        Size = Size,
        Barcode = Barcode,
        LabelKeys = LabelKeys.ToList(),
        UsageStatus = UsageStatusOrNull,
        OpenedOn = OpenedOnOrNull,
        PeriodAfterOpeningMonths = PeriodAfterOpeningMonths,
        ExpiresOn = ExpiresOnOrNull,
        PurchaseDate = PurchaseDateOrNull,
        RetailPrice = RetailPrice,
        PurchasePrice = PurchasePriceOrNull,
        PurchaseOrigin = PurchaseOriginOrNull,
        Notes = Notes,
        ThumbnailUrl = ThumbnailUrl
    };

    public UpdateProductRequest ToUpdateRequest() => new()
    {
        Name = Name,
        Brand = Brand,
        Category = CategoryOrOther,
        Type = Type,
        Line = Line,
        ColourFamilyKey = ColourFamilyKey,
        Shade = Shade,
        FinishKey = FinishKey,
        Edition = Edition,
        Status = Status,
        Quantity = Quantity,
        Size = Size,
        Barcode = Barcode,
        LabelKeys = LabelKeys.ToList(),
        UsageStatus = UsageStatusOrNull,
        OpenedOn = OpenedOnOrNull,
        PeriodAfterOpeningMonths = PeriodAfterOpeningMonths,
        ExpiresOn = ExpiresOnOrNull,
        PurchaseDate = PurchaseDateOrNull,
        RetailPrice = RetailPrice,
        PurchasePrice = PurchasePriceOrNull,
        PurchaseOrigin = PurchaseOriginOrNull,
        Notes = Notes,
        ThumbnailUrl = ThumbnailUrl
    };

    /// <summary>The form asks for a category before it can be saved.</summary>
    private ProductCategory CategoryOrOther => Category ?? ProductCategory.Other;

    // Wishlist items have not been bought yet, so how they are used and their purchase details are left out.

    private bool IsOwned => Status == CollectionStatus.Owned;

    /// <summary>What was filled in, but is left out when it is saved: a product on the wishlist can't have it.</summary>
    public IReadOnlyList<string> Removed => IsOwned
        ? []
        : new (string Name, bool IsFilledIn)[]
            {
                ("price paid", PurchasePrice is not null),
                ("purchase date", PurchaseDate is not null),
                ("how you got it", PurchaseOrigin is not null),
                ("usage status", UsageStatus is not null),
                ("opening date", UsageStatus.HasBeenOpened() && OpenedOn is not null),
                ("expiry date", ExpiresOn is not null)
            }
            .Where(detail => detail.IsFilledIn).Select(detail => detail.Name).ToList();

    private UsageStatus? UsageStatusOrNull => IsOwned ? UsageStatus : null;

    private DateOnly? OpenedOnOrNull => IsOwned && UsageStatus.HasBeenOpened() ? DateOrNull(OpenedOn) : null;

    private DateOnly? ExpiresOnOrNull => IsOwned ? DateOrNull(ExpiresOn) : null;

    private DateOnly? PurchaseDateOrNull => IsOwned ? DateOrNull(PurchaseDate) : null;

    private decimal? PurchasePriceOrNull => IsOwned ? PurchasePrice : null;

    private PurchaseOrigin? PurchaseOriginOrNull => IsOwned ? PurchaseOrigin : null;

    private static DateOnly? DateOrNull(DateTime? date) => date is { } value ? DateOnly.FromDateTime(value) : null;
}
