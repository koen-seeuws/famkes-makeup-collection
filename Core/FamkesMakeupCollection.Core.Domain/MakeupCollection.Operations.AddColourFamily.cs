namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    private const string ColourFamilyKind = "colour family";

    /// <summary>Adds a colour family that products can belong to.</summary>
    public MakeupCollection AddColourFamily(string name) =>
        this with { ColourFamilies = ColourFamilies.AddChoice(new ColourFamily { Key = Guid.NewGuid(), Name = name }, ColourFamilyKind) };
}
