namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>
/// Stores accounts and invites. Every method is atomic on its own: accounts live outside the makeup collection's unit
/// of work, so the command handlers that use this service are not wrapped in a transaction.
/// </summary>
public interface IAccountService
{
    /// <param name="createdBy">The id of the administrator creating the invite.</param>
    Task<CreatedInviteDto> CreateInviteAsync(string createdBy, string? note, TimeSpan validFor, bool grantsAdmin,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes an invite that has not been used or revoked yet; returns whether it was revoked.</summary>
    Task<bool> RevokeInviteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Revokes every unused invite that would make its account an administrator.</summary>
    Task RevokeOpenAdminInvitesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the account and marks the invite as used, together or not at all (so an invite never creates two
    /// accounts). Validation problems, like a taken email or a weak password, come back as errors.
    /// </summary>
    Task<RedeemInviteResultDto> RedeemInviteAsync(string token, string firstName, string lastName, string email,
        string password, CancellationToken cancellationToken = default);

    Task<bool> HasAdminAsync(CancellationToken cancellationToken = default);

    /// <summary>The account that signs in with this email address. Empty when there is none.</summary>
    Task<AccountDto?> FindAccountByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>The accounts with these ids, in no particular order. Ones that don't exist (any more) are left out.</summary>
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default);
}
