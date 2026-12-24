namespace FamkesMakeupCollection.Presentation.Contracts.Account;

public record ChangeNameRequest
{
    public const int MaxNameLength = 100;

    public required string FirstName { get; init; }
    public required string LastName { get; init; }
}
