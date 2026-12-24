namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>
/// An email address that an account had before. Whoever gets its emails can put it back for a while, in case somebody else
/// changed it. Only kept for addresses that were confirmed.
/// </summary>
public sealed class PreviousEmail
{
    /// <summary>SHA-256 hash (hex) of the secret token in the link to put the email address back.</summary>
    public required string TokenHash { get; set; }

    public required string UserId { get; set; }
    public required string Email { get; set; }

    /// <summary>When the account got another email address.</summary>
    public DateTime ReplacedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
