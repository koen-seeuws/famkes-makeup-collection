using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

/// <summary>
/// Base repository that persists an aggregate through a separate EF data model (<typeparamref name="TEntity"/>).
/// Derived repositories supply the key lookup and the mapping in both directions.
/// </summary>
public abstract class BaseRepository<TAggregate, TAggregateKey, TEntity> : IRepository<TAggregate, TAggregateKey> 
    where TAggregate : class, IAggregate<TAggregateKey>
    where TEntity : class
{
    // SQLITE_CONSTRAINT_UNIQUE, SQLITE_CONSTRAINT_PRIMARYKEY and SQLITE_CONSTRAINT_FOREIGNKEY (https://sqlite.org/rescode.html).
    private const int SqliteUniqueConstraint = 2067;
    private const int SqlitePrimaryKeyConstraint = 1555;
    private const int SqliteForeignKeyConstraint = 787;

    protected DbSet<TEntity> DbSet { get; }
    protected MakeupCollectionDbContext Context { get; }

    protected BaseRepository(MakeupCollectionDbContext dbContext)
    {
        DbSet = dbContext.Set<TEntity>();
        Context = dbContext;
    }

    public async Task<TAggregate?> GetAsync(TAggregateKey key, CancellationToken ct = default)
    {
        var entity = await StoredEntityAsync(key, ct);

        return entity is null ? null : ToAggregate(entity);
    }

    public async Task SaveAsync(TAggregate aggregate, CancellationToken ct = default)
    {
        var entity = await FindEntityAsync(aggregate.AggregateKey, ct);

        if (entity is null)
        {
            entity = await CreateEntityAsync(aggregate, ct);
            DbSet.Add(entity);
        }

        ApplyToEntity(aggregate, entity);

        await SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(TAggregate aggregate, CancellationToken ct = default)
    {
        if (await FindEntityAsync(aggregate.AggregateKey, ct) is not { } entity)
            return;

        DbSet.Remove(entity);

        await SaveChangesAsync(ct);
    }

    private async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await Context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || IsConflict(ex.InnerException))
        {
            // Somebody else deleted it, or something in it, between loading and saving it, or added the same.
            throw new InvalidOperationException("It was changed in the meantime. Try again.", ex);
        }
    }

    /// <summary>Whether the database refused a row because there already is one like it, or because what it refers to is gone.</summary>
    private static bool IsConflict(Exception? exception) => exception
        is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation }
        or SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint or SqlitePrimaryKeyConstraint or SqliteForeignKeyConstraint };

    /// <summary>The query used to load the full aggregate (override to add <c>Include</c>s).</summary>
    protected virtual IQueryable<TEntity> Query() => DbSet;

    /// <summary>Predicate matching the entity that stores the aggregate with the given key.</summary>
    protected abstract Expression<Func<TEntity, bool>> HasKey(TAggregateKey key);

    /// <summary>Creates a new (empty) root entity for an aggregate that is saved for the first time.</summary>
    protected abstract Task<TEntity> CreateEntityAsync(TAggregate aggregate, CancellationToken ct);

    /// <summary>Maps a loaded entity graph to the domain aggregate.</summary>
    protected abstract TAggregate ToAggregate(TEntity entity);

    /// <summary>Synchronises the (tracked) entity graph with the state of the aggregate.</summary>
    protected abstract void ApplyToEntity(TAggregate aggregate, TEntity entity);

    /// <summary>
    /// What <see cref="GetAsync"/> loaded, not what is stored by now: rows that were added in the meantime are not in the
    /// aggregate, so comparing it with those would delete them.
    /// </summary>
    private async Task<TEntity?> FindEntityAsync(TAggregateKey key, CancellationToken ct) =>
        DbSet.Local.FirstOrDefault(HasKey(key).Compile()) ?? await StoredEntityAsync(key, ct);

    private Task<TEntity?> StoredEntityAsync(TAggregateKey key, CancellationToken ct) =>
        Query().SingleOrDefaultAsync(HasKey(key), ct);
}
