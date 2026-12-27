namespace FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;

/// <summary>Adds a finish to the signed-in user's collection.</summary>
/// <exception cref="InvalidOperationException">There already is a finish with this name.</exception>
public record AddFinishCommand : ICommand
{
    /// <summary>What it is called, e.g. "Matte".</summary>
    public required string Name { get; init; }
}
