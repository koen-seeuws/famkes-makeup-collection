using Microsoft.AspNetCore.Identity;

namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>
/// An account that signs in with its (unique) email address, which also serves as Identity's
/// <see cref="IdentityUser.UserName"/>. Its <see cref="IdentityUser{TKey}.Id"/> owns the user's makeup collection, so
/// the collection stays put should the email address ever change.
/// </summary>
public sealed class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When a link to choose a new password was last emailed, so that isn't done over and over. Empty once the password
    /// was changed with it.
    /// </summary>
    public DateTime? PasswordResetSentAt { get; set; }

    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public bool CapitaliseNames { get; set; }
}
