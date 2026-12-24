namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>
/// Somebody who signed up with an invite, but still has to confirm their email address. Only then they get an account, so
/// nothing else has to take accounts into account that may belong to a mistyped address. Until then the invite stays open:
/// signing up again replaces this.
/// </summary>
public sealed class Registration
{
    /// <summary>The invite they signed up with.</summary>
    public int InviteId { get; set; }

    /// <summary>SHA-256 hash (hex) of the secret token in the link to confirm the email address.</summary>
    public required string TokenHash { get; set; }

    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }

    /// <summary>The password of the account to come, hashed the way Identity does it.</summary>
    public required string PasswordHash { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
