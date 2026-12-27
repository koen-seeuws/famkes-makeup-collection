namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Gives a finish another name, also on the products that have it.</summary>
    public MakeupCollection RenameFinish(Guid finishKey, string name) => this with { Finishes = Finishes.RenameChoice(finishKey, name, FinishKind) };
}
