namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>
/// Stores accounts and invites. Every method is atomic on its own: accounts live outside the makeup collection's unit
/// of work, so the command handlers that use this service are not wrapped in a transaction.
/// </summary>
public interface IAccountService
{
    /// <param name="createdBy">The id of the administrator creating the invite.</param>
    /// <param name="email">Who the invite is for. It is only stored: this doesn't send any email.</param>
    Task<CreatedInviteDto> CreateInviteAsync(string createdBy, string? note, string? email, TimeSpan validFor, bool grantsAdmin,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes an invite that has not been used or revoked yet; returns whether it was revoked.</summary>
    Task<bool> RevokeInviteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Revokes every unused invite that would make its account an administrator.</summary>
    Task RevokeOpenAdminInvitesAsync(CancellationToken cancellationToken = default);

    /// <summary>Remembers that this invite was just emailed, so whoever uses it there has shown that the address is theirs.</summary>
    Task MarkInviteEmailedAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the account and marks the invite as used, together or not at all (so an invite never creates two
    /// accounts). Validation problems, like a taken email or a weak password, come back as errors.
    /// </summary>
    /// <param name="confirmEmail">
    /// Whether somebody has to confirm their email address first, unless the invite was emailed to it. Then the reply only
    /// has a token for <see cref="ConfirmEmailAsync"/>: there is no account yet, and the invite can still be used.
    /// </param>
    Task<RedeemInviteResultDto> RedeemInviteAsync(string token, string firstName, string lastName, string email,
        string password, bool confirmEmail, CancellationToken cancellationToken = default);

    /// <summary>Forgets somebody who signed up, because the token to confirm their email address could not be sent.</summary>
    Task ForgetRegistrationAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the account of somebody who signed up, with the token that was sent to their email address, and marks the
    /// invite as used. Replies why not, e.g. an expired token; empty when it was.
    /// </summary>
    Task<IReadOnlyList<string>> ConfirmEmailAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// A token to choose a new password for the account with this email address. Empty when there is no such account, or
    /// when it was sent one less than <paramref name="interval"/> ago.
    /// </summary>
    Task<PasswordResetDto?> CreatePasswordResetAsync(string email, TimeSpan interval, CancellationToken cancellationToken = default);

    /// <summary>Remembers that this account was just sent a token to choose a new password.</summary>
    Task MarkPasswordResetSentAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the password with a token that was sent, and lets the account sign in again if it was locked out. Replies
    /// why the password was not changed, e.g. an expired token or a weak password; empty when it was.
    /// </summary>
    Task<IReadOnlyList<string>> ResetPasswordAsync(string userId, string token, string password,
        CancellationToken cancellationToken = default);

    Task ChangeNameAsync(string userId, string firstName, string lastName, CancellationToken cancellationToken = default);

    Task ChangePreferencesAsync(string userId, bool capitaliseNames, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the password of somebody who knows the current one. Replies why it was not changed, e.g. a wrong or weak
    /// password; empty when it was. Wrong passwords count as failed attempts to sign in.
    /// </summary>
    Task<IReadOnlyList<string>> ChangePasswordAsync(string userId, string currentPassword, string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Remembers which email address somebody wants, instead of an earlier one, and replies with a token for
    /// <see cref="ConfirmEmailChangeAsync"/>. The account stays the same until then. Wrong passwords count as failed
    /// attempts to sign in.
    /// </summary>
    Task<EmailChangeResultDto> CreateEmailChangeAsync(string userId, string email, string password,
        CancellationToken cancellationToken = default);

    /// <summary>Forgets which email address somebody wants, because the token to confirm it could not be sent.</summary>
    Task ForgetEmailChangeAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the email address of an account, with the token that was sent to the new one. Replies with the old one and
    /// a token for <see cref="UndoEmailChangeAsync"/>, or why it was not changed, e.g. an expired token or one for another
    /// account.
    /// </summary>
    Task<EmailChangedResultDto> ConfirmEmailChangeAsync(string userId, string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Puts the old email address of an account back together with a new password, with the token that was sent to that
    /// address, and lets the account sign in again if it was locked out. Tokens for the addresses it had since then stop
    /// working: they belong to whoever changed it. Replies why it was not put back, e.g. an expired token or a weak password.
    /// </summary>
    Task<EmailChangedResultDto> UndoEmailChangeAsync(string token, string password, CancellationToken cancellationToken = default);

    Task<bool> HasAdminAsync(CancellationToken cancellationToken = default);

    /// <summary>The account that signs in with this email address. Empty when there is none.</summary>
    Task<AccountDto?> FindAccountByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>The accounts with these ids, in no particular order. Ones that don't exist (any more) are left out.</summary>
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default);
}
