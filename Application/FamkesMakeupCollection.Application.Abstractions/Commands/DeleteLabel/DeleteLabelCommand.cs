namespace FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;

/// <summary>Deletes a label of the signed-in user, and takes it off the products that have it.</summary>
/// <exception cref="KeyNotFoundException">There is no such label in the collection of the signed-in user.</exception>
public record DeleteLabelCommand : ICommand
{
    public required Guid LabelKey { get; init; }
}
