namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Deletes a label, and takes it off the products that have it.</summary>
    public MakeupCollection DeleteLabel(Guid labelKey) => this with { Labels = Labels.DeleteChoice(labelKey, LabelKind) };
}
