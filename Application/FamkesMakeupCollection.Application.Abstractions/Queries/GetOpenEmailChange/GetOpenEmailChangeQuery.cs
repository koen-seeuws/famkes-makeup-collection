namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailChange;

/// <summary>
/// The new email address behind a link to confirm it, if the link still works and is meant for the signed-in user.
/// </summary>
public record GetOpenEmailChangeQuery : IQuery<GetOpenEmailChangeQueryReply?>
{
    public required string Token { get; init; }
}

/// <summary>A link that can still be used.</summary>
public record GetOpenEmailChangeQueryReply
{
    /// <summary>The email address to confirm.</summary>
    public required string Email { get; init; }
}
