namespace FamkesMakeupCollection.Presentation.Contracts;

/// <summary>An item that was just added.</summary>
public record AddItemResponse
{
    public required Guid Key { get; init; }
}
