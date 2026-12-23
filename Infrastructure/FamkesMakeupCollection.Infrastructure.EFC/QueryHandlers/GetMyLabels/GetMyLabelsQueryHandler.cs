using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyLabels;

public class GetMyLabelsQueryHandler : IQueryHandler<GetMyLabelsQuery, IReadOnlyList<GetMyLabelsQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;

    public GetMyLabelsQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
    }

    public async Task<IReadOnlyList<GetMyLabelsQueryReply>> HandleAsync(GetMyLabelsQuery query, CancellationToken ct = default)
    {
        var (owner, _) = await _readableCollections.GetAsync(query.CollectionKey, ct);

        var labels = await _dbContext.Labels
            .Where(label => label.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            .Select(label => new GetMyLabelsQueryReply
            {
                Key = label.Key,
                Name = label.Name,
                ProductCount = label.Products.Count
            })
            .ToListAsync(ct);

        // Not by the database: each one has its own idea of where lower case goes.
        return labels.OrderBy(label => label.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
