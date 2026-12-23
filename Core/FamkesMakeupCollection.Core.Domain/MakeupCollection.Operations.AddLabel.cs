using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Adds a label to mark products with.</summary>
    public MakeupCollection AddLabel(string name) =>
        this with { Labels = Labels.Add(new CollectionLabel { Key = Guid.NewGuid(), Name = NewLabelName(name) }) };

    /// <param name="name">What the label will be called.</param>
    /// <param name="labelKey">The label that gets the name. Empty when it is a new one.</param>
    private string NewLabelName(string name, Guid? labelKey = null)
    {
        var normalised = ItemValidation.Required(name, "name", CollectionItemLimits.MaxShortTextLength);

        return Labels.Find(l => l.Key != labelKey && string.Equals(l.Name, normalised, StringComparison.OrdinalIgnoreCase)) is { } same
            ? throw new InvalidOperationException($"There already is a label '{same.Name}'.")
            : normalised;
    }
}
