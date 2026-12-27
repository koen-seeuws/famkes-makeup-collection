namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Deletes a finish, and takes it off the products that have it.</summary>
    public MakeupCollection DeleteFinish(Guid finishKey) => this with { Finishes = Finishes.DeleteChoice(finishKey, FinishKind) };
}
