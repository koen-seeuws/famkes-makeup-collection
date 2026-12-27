namespace FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;

/// <summary>Adds a colour family to the signed-in user's collection.</summary>
/// <exception cref="InvalidOperationException">There already is a colour family with this name.</exception>
public record AddColourFamilyCommand : ICommand
{
    /// <summary>What it is called, e.g. "Red".</summary>
    public required string Name { get; init; }
}
