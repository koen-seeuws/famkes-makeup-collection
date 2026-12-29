using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;
using Domain = FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

/// <summary>What storing a product and a tool have in common: each is a row of its own in a collection.</summary>
public abstract class CollectionItemRepository<TItem, TRow> : BaseRepository<TItem, Guid, TRow>
    where TItem : Domain.CollectionItem
    where TRow : CollectionItem
{
    protected CollectionItemRepository(MakeupCollectionDbContext dbContext) : base(dbContext)
    {
    }

    protected override IQueryable<TRow> Query() => DbSet.Include(row => row.MakeupCollection);

    protected override Expression<Func<TRow, bool>> HasKey(Guid key) => row => row.Key == key;

    /// <summary>The query used to find the collection of a new item (override to add <c>Include</c>s).</summary>
    protected virtual IQueryable<MakeupCollection> Collections() => Context.MakeupCollections;

    /// <summary>Creates a row for a new item, without its collection.</summary>
    protected abstract TRow CreateRow(TItem item);

    protected override async Task<TRow> CreateEntityAsync(TItem item, CancellationToken ct)
    {
        var row = CreateRow(item);
        // Only here: saving it again never changes when it was added.
        row.AddedAt = item.AddedAt;
        // Somebody's first item also creates their collection.
        row.MakeupCollection = await Collections()
                .SingleOrDefaultAsync(c => c.Owner.ToUpper() == item.CollectionKey.ToUpper(), ct)
            ?? MakeupCollectionRepository.NewRow(Domain.MakeupCollection.New(item.CollectionKey));
        return row;
    }
}
