namespace FamkesMakeupCollection.Application.Abstractions.Commands.StopSharingCollection;

/// <summary>Stops sharing the signed-in user's collection with somebody.</summary>
public record StopSharingCollectionCommand : ICommand
{
    /// <summary>The account id of whom it is shared with.</summary>
    public required string UserId { get; init; }
}
