using System.Collections.Immutable;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;
using Domain = FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

/// <summary>Stores account ids in upper case, as they are the same in upper and lower case.</summary>
public class MakeupCollectionRepository : BaseRepository<Domain.MakeupCollection, string, MakeupCollection>
{
    public MakeupCollectionRepository(MakeupCollectionDbContext dbContext) : base(dbContext)
    {
    }

    protected override IQueryable<MakeupCollection> Query() => DbSet.Include(row => row.Members).Include(row => row.Labels)
        .Include(row => row.ColourFamilies)
        .Include(row => row.Finishes)
        .AsSplitQuery();

    protected override Expression<Func<MakeupCollection, bool>> HasKey(string key) => row => row.Owner.ToUpper() == key.ToUpper();

    protected override Task<MakeupCollection> CreateEntityAsync(Domain.MakeupCollection collection, CancellationToken ct) =>
        Task.FromResult(NewRow(collection));

    /// <summary>The row of a collection that is not stored yet, with what is in it.</summary>
    public static MakeupCollection NewRow(Domain.MakeupCollection collection)
    {
        var row = new MakeupCollection { Owner = collection.Key.ToUpper() };
        Apply(collection, row);
        return row;
    }

    protected override Domain.MakeupCollection ToAggregate(MakeupCollection row) => new()
    {
        Key = row.Owner,
        Members = row.Members
            .OrderBy(m => m.Id)
            .Select(m => new Domain.CollectionMember { UserId = m.UserId, Role = m.Role })
            .ToImmutableList(),
        ColourFamilies = row.ColourFamilies
            .Select(f => new Domain.ColourFamily { Key = f.Key, Name = f.Name })
            .ToImmutableList(),
        Labels = row.Labels
            .Select(l => new Domain.CollectionLabel { Key = l.Key, Name = l.Name })
            .ToImmutableList(),
        Finishes = row.Finishes
            .Select(f => new Domain.CollectionFinish { Key = f.Key, Name = f.Name })
            .ToImmutableList()
    };

    protected override void ApplyToEntity(Domain.MakeupCollection collection, MakeupCollection row) => Apply(collection, row);

    private static void Apply(Domain.MakeupCollection collection, MakeupCollection row)
    {
        row.Members.RemoveAll(stored => !collection.Members.Exists(m => IsRowOf(stored, m)));

        foreach (var member in collection.Members)
        {
            var stored = row.Members.Find(m => IsRowOf(m, member));
            if (stored is null)
                row.Members.Add(stored = new CollectionMember { UserId = member.UserId.ToUpper() });
            stored.Role = member.Role;
        }

        SynchroniseChoices(row.ColourFamilies, collection.ColourFamilies, create: f => new ColourFamily { Key = f.Key, Name = f.Name });
        SynchroniseChoices(row.Labels, collection.Labels, create: l => new Label { Key = l.Key, Name = l.Name });
        SynchroniseChoices(row.Finishes, collection.Finishes, create: f => new Finish { Key = f.Key, Name = f.Name });
    }

    /// <summary>Makes the tracked rows match the labels, or another kind of choices: removes, adds and renames them.</summary>
    private static void SynchroniseChoices<TRow, TChoice>(List<TRow> rows, IReadOnlyCollection<TChoice> choices, Func<TChoice, TRow> create)
        where TRow : CollectionChoice
        where TChoice : Domain.CollectionChoice
    {
        rows.RemoveAll(stored => choices.All(c => c.Key != stored.Key));

        foreach (var choice in choices)
        {
            var stored = rows.Find(c => c.Key == choice.Key);
            if (stored is null)
                rows.Add(stored = create(choice));
            stored.Name = choice.Name;
        }
    }

    private static bool IsRowOf(CollectionMember row, Domain.CollectionMember member) =>
        string.Equals(row.UserId, member.UserId, StringComparison.OrdinalIgnoreCase);
}
