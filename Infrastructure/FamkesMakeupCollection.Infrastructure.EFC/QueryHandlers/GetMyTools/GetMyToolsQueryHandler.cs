using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyTools;

public record GetMyToolsQueryHandler : IQueryHandler<GetMyToolsQuery, IReadOnlyList<GetMyToolsQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;

    public GetMyToolsQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
    }

    public async Task<IReadOnlyList<GetMyToolsQueryReply>> HandleAsync(GetMyToolsQuery query, CancellationToken ct = default)
    {
        var (owner, role) = await _readableCollections.GetAsync(query.CollectionKey, ct);
        var seesPricesAndNotes = role.SeesPricesAndNotes();

        return await _dbContext.Tools
            .Where(tool => tool.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            // In the order they were added.
            .OrderBy(tool => tool.Id)
            .Select(tool => new GetMyToolsQueryReply
            {
                Key = tool.Key,
                Name = tool.Name,
                Type = tool.Type,
                Brand = tool.Brand,
                Model = tool.Model,
                Colour = tool.Colour,
                Quantity = tool.Quantity,
                Condition = tool.Condition,
                Status = tool.Status,
                PurchaseDate = tool.PurchaseDate,
                RetailPrice = seesPricesAndNotes ? tool.RetailPrice : null,
                PurchasePrice = seesPricesAndNotes ? tool.PurchasePrice : null,
                PurchaseOrigin = tool.PurchaseOrigin,
                AddedAt = tool.AddedAt,
                Notes = seesPricesAndNotes ? tool.Notes : null,
                ThumbnailUrl = tool.ThumbnailUrl,
                PictureKeys = tool.Pictures.OrderBy(picture => picture.Position).Select(picture => picture.Key).ToList(),
                ThumbnailPictureKey = tool.Pictures
                    .Where(picture => picture.IsThumbnail)
                    .Select(picture => (Guid?)picture.Key)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);
    }
}
