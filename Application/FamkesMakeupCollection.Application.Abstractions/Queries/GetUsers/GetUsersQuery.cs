namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetUsers;

/// <summary>All accounts, by last and first name (administrators only).</summary>
public record GetUsersQuery : IQuery<IReadOnlyList<GetUsersQueryReply>>;

/// <summary>An account of this collection.</summary>
public record GetUsersQueryReply
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }
    public required DateTime CreatedAt { get; init; }
}
