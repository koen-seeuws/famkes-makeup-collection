namespace FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;

/// <summary>Gives a label of the signed-in user another name, also on the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such label in the collection of the signed-in user.</exception>
/// <exception cref="InvalidOperationException">There already is a label with this name.</exception>
public record RenameLabelCommand : ICommand
{
    public required Guid LabelKey { get; init; }

    /// <summary>What it is called, e.g. "Vegan".</summary>
    public required string Name { get; init; }
}
