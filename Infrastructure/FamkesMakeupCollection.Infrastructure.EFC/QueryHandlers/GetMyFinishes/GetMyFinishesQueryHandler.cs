using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyFinishes;

public class GetMyFinishesQueryHandler : IQueryHandler<GetMyFinishesQuery, IReadOnlyList<GetMyFinishesQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;

    public GetMyFinishesQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
    }

    public async Task<IReadOnlyList<GetMyFinishesQueryReply>> HandleAsync(GetMyFinishesQuery query, CancellationToken ct = default)
    {
        var (owner, _) = await _readableCollections.GetAsync(query.CollectionKey, ct);

        var finishes = await _dbContext.Finishes
            .Where(finish => finish.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            .Select(finish => new GetMyFinishesQueryReply
            {
                Key = finish.Key,
                Name = finish.Name,
                ProductCount = finish.Products.Count
            })
            .ToListAsync(ct);

        // A collection is only stored once something is in it. Until then it has the finishes it will start with.
        if (finishes.Count == 0 && !await _dbContext.MakeupCollections.AnyAsync(c => c.Owner.ToUpper() == owner.ToUpper(), ct))
            finishes = MakeupCollection.New(owner).Finishes
                .Select(finish => new GetMyFinishesQueryReply { Key = finish.Key, Name = finish.Name, ProductCount = 0 })
                .ToList();

        // Not by the database: each one has its own idea of where lower case goes.
        return finishes.OrderBy(finish => finish.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
