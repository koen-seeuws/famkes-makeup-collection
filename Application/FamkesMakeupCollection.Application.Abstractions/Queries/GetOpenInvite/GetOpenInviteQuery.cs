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

    /// <summary>The email address the invite was sent to. The account can still get another one.</summary>
    public string? Email { get; init; }

    /// <summary>
    /// Who signed up with it but still has to confirm their email address. They can sign up again, e.g. to correct it.
    /// </summary>
    public Registration? Unconfirmed { get; init; }

    public record Registration
    {
        public required string FirstName { get; init; }
        public required string LastName { get; init; }
        public required string Email { get; init; }
    }
}
