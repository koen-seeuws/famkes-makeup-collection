namespace FamkesMakeupCollection.Application.Abstractions.Commands.LeaveCollection;

/// <summary>Gives up the signed-in user's access to somebody else's collection.</summary>
public record LeaveCollectionCommand : ICommand
{
    public required string CollectionKey { get; init; }
}
