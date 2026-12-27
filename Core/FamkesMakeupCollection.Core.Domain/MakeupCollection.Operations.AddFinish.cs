namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    private const string FinishKind = "finish";

    /// <summary>Adds a finish that products can have.</summary>
    public MakeupCollection AddFinish(string name) =>
        this with { Finishes = Finishes.AddChoice(new CollectionFinish { Key = Guid.NewGuid(), Name = name }, FinishKind) };
}
