using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.Access;

/// <summary>Finds the collection a command changes: the user's own, or one that is shared with them as an editor.</summary>
public sealed class EditableCollections
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;

    public EditableCollections(IRepository<MakeupCollection, string> repository, IUserContext userContext)
    {
        _repository = repository;
        _userContext = userContext;
    }

    /// <summary>The key of the collection to add something to.</summary>
    /// <param name="collectionKey">Empty for the user's own collection.</param>
    /// <exception cref="KeyNotFoundException">There is no such collection, or it is not shared with the user.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may only look at it.</exception>
    public async Task<string> GetKeyAsync(string? collectionKey, CancellationToken cancellationToken)
    {
        var key = collectionKey ?? _userContext.UserId;

        // The same answer whether it exists or not, so nobody can find out which collections do.
        return await CanEditAsync(key, cancellationToken)
            ? key
            : throw new KeyNotFoundException("This collection is not shared with you (any more).");
    }

    /// <returns>Whether the user may change the collection; <c>false</c> when they can't even see it.</returns>
    /// <exception cref="UnauthorizedAccessException">The user may only look at it.</exception>
    internal async Task<bool> CanEditAsync(string collectionKey, CancellationToken cancellationToken)
    {
        // It is only stored once something is in it, or once it is shared.
        var collection = await _repository.GetAsync(collectionKey, cancellationToken) ?? new MakeupCollection { Key = collectionKey };

        return collection.RoleOf(_userContext.UserId) switch
        {
            null => false,
            { } role when role.CanEdit() => true,
            _ => throw new UnauthorizedAccessException("You can look at this collection, but not change it.")
        };
    }
}
