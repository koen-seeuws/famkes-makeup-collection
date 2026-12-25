namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>
/// The email address somebody wants for their account, as long as they still have to confirm it. Until then the account
/// keeps the old one. Asking for another address replaces this.
/// </summary>
public sealed class EmailChange
{
    /// <summary>The account it is for, and the only one that can confirm it.</summary>
    public required string UserId { get; set; }

    /// <summary>SHA-256 hash (hex) of the secret token in the link to confirm the email address.</summary>
    public required string TokenHash { get; set; }

    /// <summary>The new email address.</summary>
    public required string Email { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
