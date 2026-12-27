namespace FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;

/// <summary>Deletes a colour family of the signed-in user, and takes it off the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such colour family in the collection of the signed-in user.</exception>
public record DeleteColourFamilyCommand : ICommand
{
    public required Guid ColourFamilyKey { get; init; }
}
