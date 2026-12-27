namespace FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;

/// <summary>A colour family to add to the signed-in user's collection.</summary>
public record AddColourFamilyRequest
{
    /// <summary>What it is called, e.g. "Red".</summary>
    public required string Name { get; init; }
}
