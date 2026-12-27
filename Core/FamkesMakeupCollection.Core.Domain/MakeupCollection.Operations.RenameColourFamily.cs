namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Gives a colour family another name, also on the products that have it.</summary>
    public MakeupCollection RenameColourFamily(Guid labelKey, string name) => this with { ColourFamilies = ColourFamilies.RenameChoice(labelKey, name, ColourFamilyKind) };
}
