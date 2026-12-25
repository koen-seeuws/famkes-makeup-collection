namespace FamkesMakeupCollection.Application.Abstractions.Commands.ChangeName;

/// <summary>Changes the name of the signed-in user.</summary>
public record ChangeNameCommand : ICommand
{
    public const int MaxNameLength = 100;

    public required string FirstName { get; init; }
    public required string LastName { get; init; }
}
