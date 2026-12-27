namespace FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;

/// <summary>Another name for a colour family.</summary>
public record RenameColourFamilyRequest
{
    public required string Name { get; init; }
}
