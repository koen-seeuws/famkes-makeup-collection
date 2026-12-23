using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

public class Product : CollectionItem
{
    public required string Name { get; set; }
    public required string Brand { get; set; }
    public ProductCategory Category { get; set; }
    public string? Type { get; set; }
    public string? Line { get; set; }
    public string? Shade { get; set; }
    public ProductFinish? Finish { get; set; }
    public string? Edition { get; set; }
    public string? Size { get; set; }

    /// <summary>Stored as a primitive collection (a JSON column on SQLite, an array on PostgreSQL).</summary>
    public List<string> Labels { get; set; } = [];

    public string? Barcode { get; set; }

    public UsageStatus? UsageStatus { get; set; }
    public DateOnly? OpenedOn { get; set; }
    public int? PeriodAfterOpeningMonths { get; set; }
    public DateOnly? ExpiresOn { get; set; }

    public List<ProductPicture> Pictures { get; set; } = [];
}
