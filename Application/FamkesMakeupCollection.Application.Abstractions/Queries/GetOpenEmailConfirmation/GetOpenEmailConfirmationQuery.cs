namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailConfirmation;

/// <summary>Who signed up, behind a link to confirm their email address, if the link still works. Needs no signed-in user.</summary>
public record GetOpenEmailConfirmationQuery : IQuery<GetOpenEmailConfirmationQueryReply?>
{
    public required string Token { get; init; }
}

/// <summary>A link that can still be used.</summary>
public record GetOpenEmailConfirmationQueryReply
{
    /// <summary>The email address to confirm.</summary>
    public required string Email { get; init; }
}
