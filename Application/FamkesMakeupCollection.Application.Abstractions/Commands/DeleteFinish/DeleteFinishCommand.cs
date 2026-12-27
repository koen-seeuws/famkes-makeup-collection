namespace FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;

/// <summary>Deletes a finish of the signed-in user, and takes it off the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such finish in the collection of the signed-in user.</exception>
public record DeleteFinishCommand : ICommand
{
    public required Guid FinishKey { get; init; }
}
