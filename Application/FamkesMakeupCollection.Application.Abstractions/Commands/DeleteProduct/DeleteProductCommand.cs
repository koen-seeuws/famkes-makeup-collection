namespace FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;

public record DeleteProductCommand : ICommand
{
    public required Guid Key { get; init; }
}
