using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;
using static FamkesMakeupCollection.Infrastructure.EFC.Repositories.ItemRowMapping;
using Domain = FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

public class ToolRepository : CollectionItemRepository<Domain.Tool, Tool>
{
    public ToolRepository(MakeupCollectionDbContext dbContext) : base(dbContext)
    {
    }

    protected override IQueryable<Tool> Query() => base.Query().Include(row => row.Pictures);

    protected override Tool CreateRow(Domain.Tool tool) => new() { Key = tool.Key, Name = tool.Name };

    protected override Domain.Tool ToAggregate(Tool row) => new()
    {
        Key = row.Key,
        CollectionKey = row.MakeupCollection.Owner,
        AddedAt = row.AddedAt,
        Name = row.Name,
        Type = row.Type,
        Brand = row.Brand,
        Model = row.Model,
        Colour = row.Colour,
        Quantity = row.Quantity,
        Condition = row.Condition,
        Status = row.Status,
        PurchaseDate = row.PurchaseDate,
        RetailPrice = row.RetailPrice,
        PurchasePrice = row.PurchasePrice,
        PurchaseOrigin = row.PurchaseOrigin,
        Notes = row.Notes,
        ThumbnailUrl = row.ThumbnailUrl,
        Pictures = ToItemPictures(row.Pictures)
    };

    protected override void ApplyToEntity(Domain.Tool tool, Tool row)
    {
        row.Name = tool.Name;
        row.Type = tool.Type;
        row.Brand = tool.Brand;
        row.Model = tool.Model;
        row.Colour = tool.Colour;
        row.Condition = tool.Condition;
        ApplyCommon(row, tool.Quantity, tool.Status, tool.PurchaseDate, tool.RetailPrice, tool.PurchasePrice,
            tool.PurchaseOrigin, tool.Notes, tool.ThumbnailUrl);
        SynchronisePictures(row.Pictures, tool.Pictures,
            create: p => new ToolPicture { Key = p.Key, ContentType = p.ContentType });
    }
}
