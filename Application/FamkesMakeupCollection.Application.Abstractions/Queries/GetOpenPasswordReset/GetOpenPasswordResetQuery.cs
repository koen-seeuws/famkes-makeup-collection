namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenPasswordReset;

/// <summary>The account behind a link to choose a new password, if the link still works. Needs no signed-in user.</summary>
public record GetOpenPasswordResetQuery : IQuery<GetOpenPasswordResetQueryReply?>
{
    public required string UserId { get; init; }
    public required string Token { get; init; }
}

/// <summary>A link that can still be used.</summary>
public record GetOpenPasswordResetQueryReply
{
    /// <summary>The email address of the account whose password will change.</summary>
    public required string Email { get; init; }
}
