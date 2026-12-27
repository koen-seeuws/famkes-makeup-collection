namespace FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;

/// <summary>Gives a colour family of the signed-in user another name, also on the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such colour family in the collection of the signed-in user.</exception>
/// <exception cref="InvalidOperationException">There already is a colour family with this name.</exception>
public record RenameColourFamilyCommand : ICommand
{
    public required Guid ColourFamilyKey { get; init; }

    /// <summary>What it is called, e.g. "Red".</summary>
    public required string Name { get; init; }
}
