namespace FamkesMakeupCollection.Presentation.Contracts.Labels;

/// <summary>Another name for a label.</summary>
public record RenameLabelRequest
{
    public required string Name { get; init; }
}
