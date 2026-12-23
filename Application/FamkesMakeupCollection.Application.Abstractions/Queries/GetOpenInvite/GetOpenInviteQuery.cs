namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenInvite;

/// <summary>The invite behind a link, if it can still be used to create an account. Needs no signed-in user.</summary>
public record GetOpenInviteQuery : IQuery<GetOpenInviteQueryReply?>
{
    public required string Token { get; init; }
}

/// <summary>An invite that can still be used.</summary>
public record GetOpenInviteQueryReply
{
    /// <summary>The account created with it becomes the administrator.</summary>
    public required bool GrantsAdmin { get; init; }
}
