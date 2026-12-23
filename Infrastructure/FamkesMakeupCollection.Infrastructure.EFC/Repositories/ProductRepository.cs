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

    protected override IQueryable<Product> Query() => base.Query().Include(row => row.Pictures);

    protected override Product CreateRow(Domain.Product product) => new()
    {
        Key = product.Key, Name = product.Name, Brand = product.Brand
    };

    protected override Domain.Product ToAggregate(Product row) => new()
    {
        Key = row.Key,
        CollectionKey = row.MakeupCollection.Owner,
        Name = row.Name,
        Brand = row.Brand,
        Category = row.Category,
        Type = row.Type,
        Line = row.Line,
        Shade = row.Shade,
        Finish = row.Finish,
        Edition = row.Edition,
        Size = row.Size,
        Labels = row.Labels.ToList(),
        Barcode = row.Barcode,
        Quantity = row.Quantity,
        Status = row.Status,
        UsageStatus = row.UsageStatus,
        OpenedOn = row.OpenedOn,
        PeriodAfterOpeningMonths = row.PeriodAfterOpeningMonths,
        ExpiresOn = row.ExpiresOn,
        PurchaseDate = row.PurchaseDate,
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
        row.Shade = product.Shade;
        row.Finish = product.Finish;
        row.Edition = product.Edition;
        row.Size = product.Size;
        row.Labels = product.Labels.ToList();
        row.Barcode = product.Barcode;
        row.UsageStatus = product.UsageStatus;
        row.OpenedOn = product.OpenedOn;
        row.PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths;
        row.ExpiresOn = product.ExpiresOn;
        ApplyCommon(row, product.Quantity, product.Status, product.PurchaseDate, product.PurchasePrice,
            product.PurchaseOrigin, product.Notes, product.ThumbnailUrl);
        SynchronisePictures(row.Pictures, product.Pictures,
            create: p => new ProductPicture { Key = p.Key, ContentType = p.ContentType });
    }
}
