namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Gives a label another name, also on the products that have it.</summary>
    public MakeupCollection RenameLabel(Guid labelKey, string name) => this with { Labels = Labels.RenameChoice(labelKey, name, LabelKind) };
}
