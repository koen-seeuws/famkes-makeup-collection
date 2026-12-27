namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Deletes a colour family, and takes it off the products that have it.</summary>
    public MakeupCollection DeleteColourFamily(Guid labelKey) => this with { ColourFamilies = ColourFamilies.DeleteChoice(labelKey, ColourFamilyKind) };
}
