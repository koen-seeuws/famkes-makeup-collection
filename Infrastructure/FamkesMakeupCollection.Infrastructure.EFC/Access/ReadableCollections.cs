using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.Access;

/// <summary>Finds the collection a query reads: only the user's own, or one that is shared with them.</summary>
public sealed class ReadableCollections
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly IUserContext _userContext;

    public ReadableCollections(MakeupCollectionDbContext dbContext, IUserContext userContext)
    {
        _dbContext = dbContext;
        _userContext = userContext;
    }

    /// <param name="collectionKey">Empty for the user's own collection.</param>
    /// <exception cref="KeyNotFoundException">There is no such collection, or it is not shared with the user.</exception>
    public async Task<ReadableCollection> GetAsync(string? collectionKey, CancellationToken ct)
    {
        var userId = _userContext.UserId;
        if (collectionKey is null || string.Equals(collectionKey, userId, StringComparison.OrdinalIgnoreCase))
            return new ReadableCollection(userId, CollectionRole.Owner);

        var role = await _dbContext.CollectionMembers
            .Where(m => m.MakeupCollection.Owner.ToUpper() == collectionKey.ToUpper() && m.UserId.ToUpper() == userId.ToUpper())
            .Select(m => (CollectionRole?)m.Role)
            .SingleOrDefaultAsync(ct);

        // The same answer either way, so nobody can find out which collections exist.
        return role is { } shared
            ? new ReadableCollection(collectionKey, shared)
            : throw new KeyNotFoundException("This collection is not shared with you (any more).");
    }
}

/// <param name="Owner">The account id of whom it belongs to.</param>
/// <param name="Role">What the user may do with it.</param>
public sealed record ReadableCollection(string Owner, CollectionRole Role);
