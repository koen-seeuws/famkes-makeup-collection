using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

public class Product : CollectionItem
{
    public required string Name { get; set; }
    public required string Brand { get; set; }
    public ProductCategory Category { get; set; }
    public string? Type { get; set; }
    public string? Line { get; set; }

    /// <summary>A colour family of the same collection.</summary>
    public int? ColourFamilyId { get; set; }
    public ColourFamily? ColourFamily { get; set; }

    public string? Shade { get; set; }
    public string? Edition { get; set; }
    public string? Size { get; set; }

    public string? Barcode { get; set; }

    public UsageStatus? UsageStatus { get; set; }
    public DateOnly? OpenedOn { get; set; }
    public int? PeriodAfterOpeningMonths { get; set; }
    public DateOnly? ExpiresOn { get; set; }

    /// <summary>Labels of the same collection.</summary>
    public List<Label> Labels { get; set; } = [];

    /// <summary>A finish of the same collection.</summary>
    public int? FinishId { get; set; }
    public Finish? Finish { get; set; }

    public List<ProductPicture> Pictures { get; set; } = [];
}
