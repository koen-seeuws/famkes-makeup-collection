namespace FamkesMakeupCollection.Presentation.Contracts.Finishes;

/// <summary>Another name for a finish.</summary>
public record RenameFinishRequest
{
    public required string Name { get; init; }
}
