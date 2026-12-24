using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>Accounts and invites with ASP.NET Core Identity, in <see cref="AccountsDbContext"/>.</summary>
/// <remarks>Logs ids only: no names, email addresses or passwords, and no tokens, as those give access.</remarks>
internal sealed class AccountService : IAccountService
{
    private readonly AccountsDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly TimeProvider _time;
    private readonly ILogger<AccountService> _logger;

    public AccountService(AccountsDbContext db, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager,
        TimeProvider time, ILogger<AccountService> logger)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _time = time;
        _logger = logger;
    }

    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public async Task<CreatedInviteDto> CreateInviteAsync(string createdBy, string? note, string? email,
        TimeSpan validFor, bool grantsAdmin, CancellationToken cancellationToken = default)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var now = UtcNow;
        var invite = new Invite
        {
            TokenHash = Invite.HashToken(token),
            Note = note,
            Email = email,
            GrantsAdmin = grantsAdmin,
            CreatedBy = createdBy,
            CreatedAt = now,
            ExpiresAt = now + validFor
        };

        _db.Invites.Add(invite);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Invite {InviteId} was created by {CreatedBy}. It expires at {ExpiresAt:u} (grants admin: {GrantsAdmin}).",
            invite.Id, createdBy, invite.ExpiresAt, grantsAdmin);
        return new CreatedInviteDto(token, invite.ExpiresAt);
    }

    public async Task<bool> RevokeInviteAsync(int id, CancellationToken cancellationToken = default)
    {
        var now = UtcNow;

        return await _db.Invites
            .Where(i => i.Id == id && i.RedeemedAt == null && i.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.RevokedAt, now), cancellationToken) == 1;
    }

    public async Task RevokeOpenAdminInvitesAsync(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;

        var revoked = await _db.Invites
            .Where(i => i.GrantsAdmin && i.RedeemedAt == null && i.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.RevokedAt, now), cancellationToken);

        if (revoked > 0)
            _logger.LogInformation("Revoked {InviteCount} earlier administrator invites that were not used.", revoked);
    }

    public async Task<RedeemInviteResultDto> RedeemInviteAsync(string token, string firstName, string lastName,
        string email, string password, CancellationToken cancellationToken = default)
    {
        // The account and the used invite are saved together, or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var hash = Invite.HashToken(token);
        var now = UtcNow;
        var invite = await _db.Invites.AsNoTracking().SingleOrDefaultAsync(
            i => i.TokenHash == hash && i.RedeemedAt == null && i.RevokedAt == null && i.ExpiresAt > now,
            cancellationToken);
        if (invite is null)
        {
            _logger.LogWarning("No account was created: the invite link is invalid, has expired or has already been used.");
            return RedeemInviteResultDto.Failure("This invite link is invalid, has expired or has already been used.");
        }

        // Identity needs a user name: the email address doubles as one.
        var user = new AppUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName, CreatedAt = now };

        var created = await _userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            // The codes only: the descriptions repeat the email address.
            _logger.LogInformation("No account was created with invite {InviteId}: {ErrorCodes}.",
                invite.Id, created.Errors.Select(e => e.Code));
            return RedeemInviteResultDto.Failure(created.Errors
                .Where(e => e.Code is not (nameof(IdentityErrorDescriber.DuplicateUserName)
                    or nameof(IdentityErrorDescriber.InvalidUserName)))
                .Select(e => e.Description)
                .DefaultIfEmpty("The account could not be created.")
                .ToArray());
        }

        if (invite.GrantsAdmin)
        {
            if (!await _roleManager.RoleExistsAsync(AccountRoles.Admin))
                await _roleManager.CreateAsync(new IdentityRole(AccountRoles.Admin));

            var addedToRole = await _userManager.AddToRoleAsync(user, AccountRoles.Admin);
            if (!addedToRole.Succeeded)
            {
                _logger.LogError("No account was created with invite {InviteId}, as it could not be made an administrator: {ErrorCodes}.",
                    invite.Id, addedToRole.Errors.Select(e => e.Code));
                return RedeemInviteResultDto.Failure(addedToRole.Errors.Select(e => e.Description).ToArray());
            }
        }

        // Claim the invite only if nobody else did in the meantime.
        var claimed = await _db.Invites
            .Where(i => i.Id == invite.Id && i.RedeemedAt == null && i.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.RedeemedAt, now)
                .SetProperty(i => i.RedeemedBy, user.Email), cancellationToken);
        if (claimed != 1)
        {
            _logger.LogWarning("No account was created with invite {InviteId}: it was used or revoked in the meantime.", invite.Id);
            return RedeemInviteResultDto.Failure("This invite link has already been used.");
        }

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Account {UserId} was created with invite {InviteId} (admin: {IsAdmin}).",
            user.Id, invite.Id, invite.GrantsAdmin);
        return RedeemInviteResultDto.Success(user.Id);
    }

    public async Task<PasswordResetDto?> CreatePasswordResetAsync(string email, TimeSpan interval,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            _logger.LogInformation("Somebody asked for a new password, but there is no account with that email address.");
            return null;
        }

        if (user.PasswordResetSentAt is { } sentAt && UtcNow - sentAt < interval)
        {
            _logger.LogInformation("User {UserId} asked for a new password again. The link sent at {SentAt:u} still works.",
                user.Id, sentAt);
            return null;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return new PasswordResetDto(ToDto(user), PasswordResetTokens.ToLink(token));
    }

    public async Task MarkPasswordResetSentAsync(string userId, CancellationToken cancellationToken = default)
    {
        var now = UtcNow;

        await _db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordResetSentAt, now), cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ResetPasswordAsync(string userId, string token, string password,
        CancellationToken cancellationToken = default)
    {
        const string invalidLink = "This link is invalid, has expired or has already been used.";

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            _logger.LogWarning("No password was changed: the link is for an account that does not exist.");
            return [invalidLink];
        }

        // Saved together with the new password, or not at all. Whoever forgot their password may well be locked out.
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        user.PasswordResetSentAt = null;

        var changed = await _userManager.ResetPasswordAsync(user, PasswordResetTokens.FromLink(token), password);
        if (!changed.Succeeded)
        {
            _logger.LogWarning("The password of user {UserId} was not changed: {ErrorCodes}.", user.Id,
                changed.Errors.Select(e => e.Code));
            return changed.Errors
                .Select(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken) ? invalidLink : e.Description)
                .ToList();
        }

        _logger.LogInformation("User {UserId} chose a new password.", user.Id);
        return [];
    }

    public async Task<bool> HasAdminAsync(CancellationToken cancellationToken = default) =>
        (await _userManager.GetUsersInRoleAsync(AccountRoles.Admin)).Count > 0;

    public async Task<AccountDto?> FindAccountByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await _userManager.FindByEmailAsync(email) is { } user ? ToDto(user) : null;

    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken = default)
    {
        // Collections store account ids in upper case.
        var ids = userIds.Select(id => id.ToUpperInvariant()).Distinct().ToList();

        var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id.ToUpper())).ToListAsync(cancellationToken);
        return users.ConvertAll(ToDto);
    }

    private static AccountDto ToDto(AppUser user) => new(user.Id, user.FirstName, user.LastName, user.Email!);
}
