namespace FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;

public record DeleteToolCommand : ICommand
{
    public required Guid Key { get; init; }
}
