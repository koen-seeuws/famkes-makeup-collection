namespace FamkesMakeupCollection.Presentation.Contracts.Labels;

/// <summary>A label to add to the signed-in user's collection.</summary>
public record AddLabelRequest
{
    /// <summary>What it is called, e.g. "Vegan".</summary>
    public required string Name { get; init; }
}
