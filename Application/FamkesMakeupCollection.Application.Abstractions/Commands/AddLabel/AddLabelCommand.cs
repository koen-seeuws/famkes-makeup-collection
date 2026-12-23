namespace FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;

/// <summary>Adds a label to the signed-in user's collection, to mark products with.</summary>
/// <exception cref="InvalidOperationException">There already is a label with this name.</exception>
public record AddLabelCommand : ICommand
{
    /// <summary>What it is called, e.g. "Vegan".</summary>
    public required string Name { get; init; }
}
