using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Commands.ShareCollection;

/// <summary>Shares the signed-in user's collection with somebody who has an account.</summary>
/// <exception cref="InvalidOperationException">Nobody has an account with this email address, or it is already shared with them.</exception>
public record ShareCollectionCommand : ICommand
{
    /// <summary>The email address they sign in with.</summary>
    public required string Email { get; init; }

    /// <summary>Whether they can only look at it, or also change it.</summary>
    public required CollectionRole Role { get; init; }
}
