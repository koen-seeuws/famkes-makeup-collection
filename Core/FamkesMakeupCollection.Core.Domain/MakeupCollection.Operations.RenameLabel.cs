namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Gives a label another name, also on the products that have it.</summary>
    public MakeupCollection RenameLabel(Guid labelKey, string name)
    {
        var index = IndexOfLabel(labelKey);

        return this with { Labels = Labels.SetItem(index, Labels[index] with { Name = NewLabelName(name, labelKey) }) };
    }

    private int IndexOfLabel(Guid labelKey)
    {
        var index = Labels.FindIndex(l => l.Key == labelKey);

        if (index < 0)
            throw new KeyNotFoundException("This label no longer exists.");

        return index;
    }
}
