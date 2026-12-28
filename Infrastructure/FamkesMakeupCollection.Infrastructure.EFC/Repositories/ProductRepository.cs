using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;
using static FamkesMakeupCollection.Infrastructure.EFC.Repositories.ItemRowMapping;
using Domain = FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

public class ProductRepository : CollectionItemRepository<Domain.Product, Product>
{
    public ProductRepository(MakeupCollectionDbContext dbContext) : base(dbContext)
    {
    }

    protected override IQueryable<Product> Query() => base.Query()
        .Include(row => row.MakeupCollection.ColourFamilies)
        .Include(row => row.MakeupCollection.Labels)
        .Include(row => row.MakeupCollection.Finishes)
        .Include(row => row.Labels)
        .Include(row => row.Pictures)
        .AsSplitQuery();

    protected override IQueryable<MakeupCollection> Collections() => base.Collections()
        .Include(collection => collection.Labels)
        .Include(collection => collection.ColourFamilies)
        .Include(collection => collection.Finishes)
        .AsSplitQuery();

    protected override Product CreateRow(Domain.Product product) => new()
    {
        Key = product.Key, Name = product.Name, Brand = product.Brand
    };

    protected override Domain.Product ToAggregate(Product row) => new()
    {
        Key = row.Key,
        CollectionKey = row.MakeupCollection.Owner,
        AddedAt = row.AddedAt,
        Name = row.Name,
        Brand = row.Brand,
        Category = row.Category,
        Type = row.Type,
        Line = row.Line,
        ColourFamilyKey = row.ColourFamily?.Key,
        Shade = row.Shade,
        FinishKey = row.Finish?.Key,
        Edition = row.Edition,
        Size = row.Size,
        LabelKeys = row.Labels.Select(label => label.Key).ToList(),
        Barcode = row.Barcode,
        Quantity = row.Quantity,
        Status = row.Status,
        UsageStatus = row.UsageStatus,
        OpenedOn = row.OpenedOn,
        PeriodAfterOpeningMonths = row.PeriodAfterOpeningMonths,
        ExpiresOn = row.ExpiresOn,
        PurchaseDate = row.PurchaseDate,
        RetailPrice = row.RetailPrice,
        PurchasePrice = row.PurchasePrice,
        PurchaseOrigin = row.PurchaseOrigin,
        Notes = row.Notes,
        ThumbnailUrl = row.ThumbnailUrl,
        Pictures = ToItemPictures(row.Pictures)
    };

    protected override void ApplyToEntity(Domain.Product product, Product row)
    {
        row.Name = product.Name;
        row.Brand = product.Brand;
        row.Category = product.Category;
        row.Type = product.Type;
        row.Line = product.Line;
        // Only one of its own collection, like its labels.
        row.ColourFamily = row.MakeupCollection.ColourFamilies.Find(family => family.Key == product.ColourFamilyKey);
        row.Shade = product.Shade;
        // Only one of its own collection, like its labels.
        row.Finish = row.MakeupCollection.Finishes.Find(finish => finish.Key == product.FinishKey);
        row.Edition = product.Edition;
        row.Size = product.Size;
        row.Barcode = product.Barcode;
        row.UsageStatus = product.UsageStatus;
        row.OpenedOn = product.OpenedOn;
        row.PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths;
        row.ExpiresOn = product.ExpiresOn;
        ApplyCommon(row, product.Quantity, product.Status, product.PurchaseDate, product.RetailPrice, product.PurchasePrice,
            product.PurchaseOrigin, product.Notes, product.ThumbnailUrl);
        SynchroniseLabels(row, product.LabelKeys);
        SynchronisePictures(row.Pictures, product.Pictures,
            create: p => new ProductPicture { Key = p.Key, ContentType = p.ContentType });
    }

    /// <summary>
    /// Only labels of the product's own collection. One that was deleted while the product was being changed is left out, as
    /// if it was deleted right after.
    /// </summary>
    private static void SynchroniseLabels(Product row, IReadOnlyList<Guid> labelKeys)
    {
        var labels = row.MakeupCollection.Labels.Where(label => labelKeys.Contains(label.Key)).ToList();

        row.Labels.RemoveAll(label => !labels.Contains(label));
        row.Labels.AddRange(labels.Except(row.Labels).ToList());
    }
}
