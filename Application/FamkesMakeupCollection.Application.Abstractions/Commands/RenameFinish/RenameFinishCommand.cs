namespace FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;

/// <summary>Gives a finish of the signed-in user another name, also on the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such finish in the collection of the signed-in user.</exception>
/// <exception cref="InvalidOperationException">There already is a finish with this name.</exception>
public record RenameFinishCommand : ICommand
{
    public required Guid FinishKey { get; init; }

    /// <summary>What it is called, e.g. "Matte".</summary>
    public required string Name { get; init; }
}
