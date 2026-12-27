using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyColourFamilies;

public class GetMyColourFamiliesQueryHandler : IQueryHandler<GetMyColourFamiliesQuery, IReadOnlyList<GetMyColourFamiliesQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;

    public GetMyColourFamiliesQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
    }

    public async Task<IReadOnlyList<GetMyColourFamiliesQueryReply>> HandleAsync(GetMyColourFamiliesQuery query, CancellationToken ct = default)
    {
        var (owner, _) = await _readableCollections.GetAsync(query.CollectionKey, ct);

        var colourFamilies = await _dbContext.ColourFamilies
            .Where(colourFamily => colourFamily.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            .Select(colourFamily => new GetMyColourFamiliesQueryReply
            {
                Key = colourFamily.Key,
                Name = colourFamily.Name,
                ProductCount = colourFamily.Products.Count
            })
            .ToListAsync(ct);

        // A collection is only stored once something is in it. Until then it has the colour families it will start with.
        if (colourFamilies.Count == 0 && !await _dbContext.MakeupCollections.AnyAsync(c => c.Owner.ToUpper() == owner.ToUpper(), ct))
            colourFamilies = MakeupCollection.New(owner).ColourFamilies
                .Select(colourFamily => new GetMyColourFamiliesQueryReply { Key = colourFamily.Key, Name = colourFamily.Name, ProductCount = 0 })
                .ToList();

        // Not by the database: each one has its own idea of where lower case goes.
        return colourFamilies.OrderBy(colourFamily => colourFamily.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
