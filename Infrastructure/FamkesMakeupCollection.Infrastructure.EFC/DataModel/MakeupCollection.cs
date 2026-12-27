namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>What the products and tools of one owner belong to. They are not loaded with it.</summary>
public class MakeupCollection
{
    public int Id { get; set; }

    /// <summary>The account id of whom it belongs to (unique), which is the collection's key in the domain.</summary>
    public required string Owner { get; set; }

    /// <summary>Who it is shared with.</summary>
    public List<CollectionMember> Members { get; set; } = [];

    /// <summary>The colour families its products can belong to.</summary>
    public List<ColourFamily> ColourFamilies { get; set; } = [];

    /// <summary>What its products can be marked with.</summary>
    public List<Label> Labels { get; set; } = [];

    /// <summary>The finishes its products can have.</summary>
    public List<Finish> Finishes { get; set; } = [];
}
