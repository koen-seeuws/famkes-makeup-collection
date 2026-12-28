namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetCurrentUser;

/// <summary>The account of the signed-in user, to greet them and show what they may do.</summary>
/// <exception cref="UnauthorizedAccessException">Nobody is signed in.</exception>
public record GetCurrentUserQuery : IQuery<GetCurrentUserQueryReply>;

public record GetCurrentUserQueryReply
{
    public required string UserId { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }

    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public required bool CapitaliseNames { get; init; }

    /// <summary>First and last name, or the email address for an account without a name.</summary>
    public string DisplayName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}
