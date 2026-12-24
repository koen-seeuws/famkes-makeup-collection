namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;

/// <summary>An invite link and what became of it.</summary>
public record GetInvitesQueryReply
{
    public required int Id { get; init; }
    public string? Note { get; init; }

    /// <summary>The email address the invite is for, if it was filled in.</summary>
    public string? Email { get; init; }
    public bool GrantsAdmin { get; init; }

    /// <summary>The id of the administrator who created the invite ("system" for the first one).</summary>
    public required string CreatedBy { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required InviteStatus Status { get; init; }


    /// <summary>The email address of the account that was created with the invite.</summary>
    public string? RedeemedBy { get; init; }
}
