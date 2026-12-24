namespace FamkesMakeupCollection.Presentation.Contracts.Invites;

/// <summary>A new invite: its token goes into the link to send.</summary>
public record CreateInviteResponse
{
    public required string Token { get; init; }
    public required DateTime ExpiresAt { get; init; }
    /// <summary>Why the link could not be emailed; it works all the same.</summary>
    public string? EmailError { get; init; }
}
