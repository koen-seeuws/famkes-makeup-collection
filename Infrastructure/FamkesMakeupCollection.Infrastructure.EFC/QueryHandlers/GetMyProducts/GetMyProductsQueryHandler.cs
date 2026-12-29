using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyProducts;

public record GetMyProductsQueryHandler : IQueryHandler<GetMyProductsQuery, IReadOnlyList<GetMyProductsQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;

    public GetMyProductsQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
    }

    public async Task<IReadOnlyList<GetMyProductsQueryReply>> HandleAsync(GetMyProductsQuery query, CancellationToken ct = default)
    {
        var (owner, role) = await _readableCollections.GetAsync(query.CollectionKey, ct);
        var seesPricesAndNotes = role.SeesPricesAndNotes();

        return await _dbContext.Products
            .Where(product => product.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            // In the order they were added.
            .OrderBy(product => product.Id)
            .Select(product => new GetMyProductsQueryReply
            {
                Key = product.Key,
                Name = product.Name,
                Brand = product.Brand,
                Category = product.Category,
                Type = product.Type,
                Line = product.Line,
                ColourFamily = product.ColourFamily == null
                    ? null
                    : new GetMyProductsQueryReply.ColourFamilyReply { Key = product.ColourFamily.Key, Name = product.ColourFamily.Name },
                Shade = product.Shade,
                Finish = product.Finish == null
                    ? null
                    : new GetMyProductsQueryReply.FinishReply { Key = product.Finish.Key, Name = product.Finish.Name },
                Edition = product.Edition,
                Size = product.Size,
                Labels = product.Labels
                    .OrderBy(label => label.Name)
                    .Select(label => new GetMyProductsQueryReply.LabelReply { Key = label.Key, Name = label.Name })
                    .ToList(),
                Barcode = product.Barcode,
                Quantity = product.Quantity,
                Status = product.Status,
                UsageStatus = product.UsageStatus,
                OpenedOn = product.OpenedOn,
                PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
                ExpiresOn = product.ExpiresOn,
                PurchaseDate = product.PurchaseDate,
                RetailPrice = seesPricesAndNotes ? product.RetailPrice : null,
                PurchasePrice = seesPricesAndNotes ? product.PurchasePrice : null,
                PurchaseOrigin = product.PurchaseOrigin,
                AddedAt = product.AddedAt,
                Notes = seesPricesAndNotes ? product.Notes : null,
                ThumbnailUrl = product.ThumbnailUrl,
                UseBy = ProductShelfLife.UseBy(product.OpenedOn, product.PeriodAfterOpeningMonths, product.ExpiresOn),
                PictureKeys = product.Pictures.OrderBy(picture => picture.Position).Select(picture => picture.Key).ToList(),
                ThumbnailPictureKey = product.Pictures
                    .Where(picture => picture.IsThumbnail)
                    .Select(picture => (Guid?)picture.Key)
                    .FirstOrDefault()
            })
            // Otherwise every picture of a product comes once for each of its labels.
            .AsSplitQuery()
            .ToListAsync(ct);
    }
}
