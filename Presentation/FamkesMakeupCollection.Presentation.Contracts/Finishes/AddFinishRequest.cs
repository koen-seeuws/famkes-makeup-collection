namespace FamkesMakeupCollection.Presentation.Contracts.Finishes;

/// <summary>A finish to add to the signed-in user's collection.</summary>
public record AddFinishRequest
{
    /// <summary>What it is called, e.g. "Matte".</summary>
    public required string Name { get; init; }
}
