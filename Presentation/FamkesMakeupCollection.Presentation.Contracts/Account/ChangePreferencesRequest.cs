namespace FamkesMakeupCollection.Presentation.Contracts.Account;

public record ChangePreferencesRequest
{
    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public required bool CapitaliseNames { get; init; }
}
