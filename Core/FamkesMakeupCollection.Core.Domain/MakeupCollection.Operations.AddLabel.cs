namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    private const string LabelKind = "label";

    /// <summary>Adds a label to mark products with.</summary>
    public MakeupCollection AddLabel(string name) =>
        this with { Labels = Labels.AddChoice(new CollectionLabel { Key = Guid.NewGuid(), Name = name }, LabelKind) };
}
