namespace FamkesMakeupCollection.Presentation.Contracts.Users;

/// <summary>An account of this collection.</summary>
public record GetUsersResponse
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }
    public required DateTime CreatedAt { get; init; }
}
