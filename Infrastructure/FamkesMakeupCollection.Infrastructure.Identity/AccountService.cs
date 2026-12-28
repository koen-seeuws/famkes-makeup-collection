using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeEmail;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.UndoEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>Accounts and invites with ASP.NET Core Identity, in <see cref="AccountsDbContext"/>.</summary>
/// <remarks>Logs ids only: no names, email addresses or passwords, and no tokens, as those give access.</remarks>
internal sealed class AccountService : IAccountService
{
    private const string InvalidLink = "This link is invalid, has expired or has already been used.";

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
        var token = NewToken();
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

    public async Task MarkInviteEmailedAsync(string token, CancellationToken cancellationToken = default)
    {
        var hash = Invite.HashToken(token);
        var now = UtcNow;

        await _db.Invites
            .Where(i => i.TokenHash == hash)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.EmailedAt, now), cancellationToken);
    }

    public async Task<RedeemInviteResultDto> RedeemInviteAsync(string token, string firstName, string lastName,
        string email, string password, bool confirmEmail, CancellationToken cancellationToken = default)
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

        // Whoever got the invite by email has shown that the address is theirs.
        var isConfirmed = invite.EmailedAt is not null && string.Equals(invite.Email, email, StringComparison.OrdinalIgnoreCase);
        var user = NewUser(firstName, lastName, email, isConfirmed);

        var result = confirmEmail && !isConfirmed
            ? await RegisterAsync(invite, user, password, cancellationToken)
            : await CreateAccountAsync(invite, user, () => _userManager.CreateAsync(user, password), cancellationToken);

        if (result.Errors.Count == 0)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task ForgetRegistrationAsync(string token, CancellationToken cancellationToken = default)
    {
        var hash = Invite.HashToken(token);

        await _db.Registrations.Where(r => r.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ConfirmEmailAsync(string token, CancellationToken cancellationToken = default)
    {
        // The account, the used invite and the used link are saved together, or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var hash = Invite.HashToken(token);
        var now = UtcNow;
        var registration = await _db.Registrations.AsNoTracking()
            .SingleOrDefaultAsync(r => r.TokenHash == hash && r.ExpiresAt > now, cancellationToken);
        var invite = registration is null
            ? null
            : await _db.Invites.AsNoTracking().SingleOrDefaultAsync(
                i => i.Id == registration.InviteId && i.RedeemedAt == null && i.RevokedAt == null, cancellationToken);

        // Deleting it first makes a second click wait for this one, and then find nothing.
        if (registration is null || invite is null
            || await _db.Registrations.Where(r => r.TokenHash == hash).ExecuteDeleteAsync(cancellationToken) != 1)
        {
            _logger.LogWarning("No email address was confirmed: the link is invalid, has expired or has already been used.");
            return [InvalidLink];
        }

        var user = NewUser(registration.FirstName, registration.LastName, registration.Email, isConfirmed: true);
        user.PasswordHash = registration.PasswordHash;

        var result = await CreateAccountAsync(invite, user, () => _userManager.CreateAsync(user), cancellationToken);
        if (result.Errors.Count == 0)
            await transaction.CommitAsync(cancellationToken);
        return result.Errors;
    }

    private AppUser NewUser(string firstName, string lastName, string email, bool isConfirmed) => new()
    {
        // Identity needs a user name: the email address doubles as one.
        UserName = email,
        Email = email,
        EmailConfirmed = isConfirmed,
        FirstName = firstName,
        LastName = lastName,
        CreatedAt = UtcNow
    };

    /// <summary>Keeps who signed up until they confirm their email address, instead of whoever did so with this invite before.</summary>
    private async Task<RedeemInviteResultDto> RegisterAsync(Invite invite, AppUser user, string password,
        CancellationToken cancellationToken)
    {
        // What Identity checks when it creates an account, so they hear about it now instead of after confirming.
        var errors = new List<IdentityError>();
        foreach (var validator in _userManager.PasswordValidators)
            errors.AddRange((await validator.ValidateAsync(_userManager, user, password)).Errors);
        foreach (var validator in _userManager.UserValidators)
            errors.AddRange((await validator.ValidateAsync(_userManager, user)).Errors);
        if (errors.Count > 0)
            return NotCreated(invite, errors);

        // Nobody can use these any more.
        var now = UtcNow;
        await _db.Registrations.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

        var earlier = await _db.Registrations.SingleOrDefaultAsync(r => r.InviteId == invite.Id, cancellationToken);
        if (earlier is not null && string.Equals(earlier.Email, user.Email, StringComparison.OrdinalIgnoreCase)
            && now - earlier.CreatedAt < RedeemInviteCommand.ConfirmationInterval)
        {
            _logger.LogInformation("Somebody signed up with invite {InviteId} again, too soon after the last time.", invite.Id);
            return RedeemInviteResultDto.Failure(
                $"We just emailed a link to {earlier.Email}. Look in that inbox, or try again in a minute.");
        }

        var token = NewToken();
        var registration = new Registration
        {
            InviteId = invite.Id,
            TokenHash = Invite.HashToken(token),
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            PasswordHash = _userManager.PasswordHasher.HashPassword(user, password),
            CreatedAt = now,
            ExpiresAt = now + RedeemInviteCommand.ConfirmWithin
        };
        if (earlier is null)
            _db.Registrations.Add(registration);
        else
            _db.Entry(earlier).CurrentValues.SetValues(registration);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // E.g. a double click on the button: the other one gets the email.
            _logger.LogWarning(ex, "Somebody signed up with invite {InviteId} twice at the same time.", invite.Id);
            return RedeemInviteResultDto.Failure("Somebody just signed up with this invite. Look in your inbox, or try again in a minute.");
        }

        _logger.LogInformation("Somebody signed up with invite {InviteId}, and has to confirm their email address.", invite.Id);
        return RedeemInviteResultDto.MustConfirm(token);
    }

    /// <summary>Creates the account and marks the invite as used, in the transaction of the caller.</summary>
    private async Task<RedeemInviteResultDto> CreateAccountAsync(Invite invite, AppUser user, Func<Task<IdentityResult>> create,
        CancellationToken cancellationToken)
    {
        var created = await create();
        if (!created.Succeeded)
            return NotCreated(invite, created.Errors);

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
        var now = UtcNow;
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

        _logger.LogInformation("Account {UserId} was created with invite {InviteId} (admin: {IsAdmin}, confirmed email: {EmailConfirmed}).",
            user.Id, invite.Id, invite.GrantsAdmin, user.EmailConfirmed);
        return RedeemInviteResultDto.Success(user.Id);
    }

    private RedeemInviteResultDto NotCreated(Invite invite, IEnumerable<IdentityError> errors)
    {
        var reasons = errors.ToList();

        // The codes only: the descriptions repeat the email address.
        _logger.LogInformation("No account was created with invite {InviteId}: {ErrorCodes}.", invite.Id, reasons.Select(e => e.Code));
        return RedeemInviteResultDto.Failure(reasons
            .Where(e => e.Code is not (nameof(IdentityErrorDescriber.DuplicateUserName)
                or nameof(IdentityErrorDescriber.InvalidUserName)))
            .Select(e => e.Description)
            .DefaultIfEmpty("The account could not be created.")
            .ToArray());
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
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            _logger.LogWarning("No password was changed: the link is for an account that does not exist.");
            return [InvalidLink];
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
                .Select(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken) ? InvalidLink : e.Description)
                .ToList();
        }

        _logger.LogInformation("User {UserId} chose a new password.", user.Id);
        return [];
    }

    public async Task ChangeNameAsync(string userId, string firstName, string lastName, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId);
        user.FirstName = firstName;
        user.LastName = lastName;

        EnsureSaved(await _userManager.UpdateAsync(user));
        _logger.LogInformation("User {UserId} changed their name.", user.Id);
    }

    public async Task ChangePreferencesAsync(string userId, bool capitaliseNames, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId);
        user.CapitaliseNames = capitaliseNames;

        EnsureSaved(await _userManager.UpdateAsync(user));
        _logger.LogInformation("User {UserId} changed their preferences.", user.Id);
    }

    public async Task<IReadOnlyList<string>> ChangePasswordAsync(string userId, string currentPassword, string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId);
        if (await CheckPasswordAsync(user, currentPassword) is { } problem)
            return [problem];

        // Saved together with the new password. A link that was sent to choose one no longer works.
        user.PasswordResetSentAt = null;

        var changed = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changed.Succeeded)
        {
            _logger.LogInformation("The password of user {UserId} was not changed: {ErrorCodes}.", user.Id,
                changed.Errors.Select(e => e.Code));
            return changed.Errors.Select(e => e.Description).ToList();
        }

        _logger.LogInformation("User {UserId} changed their password.", user.Id);
        return [];
    }

    public async Task<EmailChangeResultDto> CreateEmailChangeAsync(string userId, string email, string password,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId);
        if (await CheckPasswordAsync(user, password) is { } problem)
            return EmailChangeResultDto.Failure(problem);

        if (await _userManager.FindByEmailAsync(email) is { } owner)
            return EmailChangeResultDto.Failure(owner.Id == user.Id
                ? "That is already your email address."
                : "Somebody already has an account with this email address.");

        // Nobody can use these any more.
        var now = UtcNow;
        await _db.EmailChanges.Where(c => c.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

        var earlier = await _db.EmailChanges.SingleOrDefaultAsync(c => c.UserId == user.Id, cancellationToken);
        if (earlier is not null && string.Equals(earlier.Email, email, StringComparison.OrdinalIgnoreCase)
            && now - earlier.CreatedAt < ChangeEmailCommand.ConfirmationInterval)
        {
            _logger.LogInformation("User {UserId} asked for the same new email address again, too soon after the last time.", user.Id);
            return EmailChangeResultDto.Failure(
                "We just emailed a link to that address. Look in that inbox, or try again in a minute.");
        }

        var token = NewToken();
        var change = new EmailChange
        {
            UserId = user.Id,
            TokenHash = Invite.HashToken(token),
            Email = email,
            CreatedAt = now,
            ExpiresAt = now + ChangeEmailCommand.ConfirmWithin
        };
        if (earlier is null)
            _db.EmailChanges.Add(change);
        else
            _db.Entry(earlier).CurrentValues.SetValues(change);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // E.g. a double click on the button: the other one gets the email.
            _logger.LogWarning(ex, "User {UserId} asked for a new email address twice at the same time.", user.Id);
            return EmailChangeResultDto.Failure("You just asked for this. Look in your new inbox, or try again in a minute.");
        }

        _logger.LogInformation("User {UserId} asked for a new email address, and has to confirm it.", user.Id);
        return EmailChangeResultDto.MustConfirm(token);
    }

    public async Task ForgetEmailChangeAsync(string token, CancellationToken cancellationToken = default)
    {
        var hash = Invite.HashToken(token);

        await _db.EmailChanges.Where(c => c.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<EmailChangedResultDto> ConfirmEmailChangeAsync(string userId, string token,
        CancellationToken cancellationToken = default)
    {
        // The new email address and the used link are saved together, or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var hash = Invite.HashToken(token);
        var now = UtcNow;
        var change = await _db.EmailChanges.AsNoTracking()
            .SingleOrDefaultAsync(c => c.TokenHash == hash && c.UserId == userId && c.ExpiresAt > now, cancellationToken);

        // Deleting it first makes a second click wait for this one, and then find nothing.
        if (change is null || await _db.EmailChanges.Where(c => c.TokenHash == hash).ExecuteDeleteAsync(cancellationToken) != 1)
        {
            _logger.LogWarning("The email address of user {UserId} was not changed: the link is invalid, has expired, has already been used or is not theirs.",
                userId);
            return EmailChangedResultDto.Failure(InvalidLink);
        }

        var user = await GetUserAsync(userId);
        var before = ToDto(user);
        // Whoever never confirmed the old address may have mistyped it: nobody else gets the account back with it.
        var undoToken = user.EmailConfirmed ? NewToken() : null;
        user.Email = change.Email;
        user.UserName = change.Email;
        user.EmailConfirmed = true;
        // A link to choose a new password that was sent to the old address no longer works.
        user.PasswordResetSentAt = null;

        // Saves the account as well. Like after a new password, they have to sign in again everywhere else.
        var changed = await _userManager.UpdateSecurityStampAsync(user);
        if (!changed.Succeeded)
        {
            // The codes only: the descriptions repeat the email address.
            _logger.LogWarning("The email address of user {UserId} was not changed: {ErrorCodes}.", user.Id,
                changed.Errors.Select(e => e.Code));
            return EmailChangedResultDto.Failure(changed.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail))
                ? "Somebody else has an account with this email address by now."
                : "Your email address could not be changed. Try again later.");
        }

        await _db.PreviousEmails.Where(p => p.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
        if (undoToken is not null)
        {
            _db.PreviousEmails.Add(new PreviousEmail
            {
                TokenHash = Invite.HashToken(undoToken),
                UserId = user.Id,
                Email = before.Email,
                ReplacedAt = now,
                ExpiresAt = now + UndoEmailChangeCommand.ValidFor
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("User {UserId} confirmed their new email address.", user.Id);
        return EmailChangedResultDto.Changed(before, undoToken);
    }

    public async Task<EmailChangedResultDto> UndoEmailChangeAsync(string token, string password,
        CancellationToken cancellationToken = default)
    {
        // The old email address, the new password and the used link are saved together, or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var hash = Invite.HashToken(token);
        var now = UtcNow;
        var previous = await _db.PreviousEmails.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TokenHash == hash && p.ExpiresAt > now, cancellationToken);

        // Deleting it first makes a second click wait for this one, and then find nothing.
        if (previous is null || await _db.PreviousEmails.Where(p => p.TokenHash == hash).ExecuteDeleteAsync(cancellationToken) != 1)
        {
            _logger.LogWarning("No old email address was put back: the link is invalid, has expired or has already been used.");
            return EmailChangedResultDto.Failure(InvalidLink);
        }

        // Whoever took over the account must not get it back with an address they gave it since then.
        await _db.PreviousEmails
            .Where(p => p.UserId == previous.UserId && p.ReplacedAt >= previous.ReplacedAt)
            .ExecuteDeleteAsync(cancellationToken);
        await _db.EmailChanges.Where(c => c.UserId == previous.UserId).ExecuteDeleteAsync(cancellationToken);

        var user = await GetUserAsync(previous.UserId);
        var before = ToDto(user);
        user.Email = previous.Email;
        user.UserName = previous.Email;
        user.EmailConfirmed = true;
        // Somebody who guessed at the password may have locked it.
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        user.PasswordResetSentAt = null;

        // Saves the account as well, and signs out everybody who was signed in to it.
        var changed = await _userManager.ResetPasswordAsync(user, await _userManager.GeneratePasswordResetTokenAsync(user), password);
        if (!changed.Succeeded)
        {
            // The codes only: some descriptions repeat the email address.
            _logger.LogWarning("The old email address of user {UserId} was not put back: {ErrorCodes}.", user.Id,
                changed.Errors.Select(e => e.Code));
            return changed.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail))
                ? EmailChangedResultDto.Failure("There is another account with this email address by now. Ask an administrator for help.")
                : EmailChangedResultDto.Failure(changed.Errors.Select(e => e.Description).ToArray());
        }

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("The old email address of user {UserId} was put back, with a new password.", user.Id);
        return string.Equals(before.Email, previous.Email, StringComparison.OrdinalIgnoreCase)
            ? EmailChangedResultDto.Unchanged()
            // Without a token: otherwise whoever took over the account could do so again.
            : EmailChangedResultDto.Changed(before, undoToken: null);
    }

    private async Task<AppUser> GetUserAsync(string userId) =>
        await _userManager.FindByIdAsync(userId) ?? throw new UnauthorizedAccessException("Your account no longer exists.");

    /// <summary>
    /// Why this isn't the password of the account; empty when it is. Too many wrong ones lock the account like they do on
    /// the sign-in page, so nobody can keep guessing on a device where somebody else is signed in.
    /// </summary>
    private async Task<string?> CheckPasswordAsync(AppUser user, string password)
    {
        const string tooManyAttempts = "Too many failed attempts. Try again in a few minutes.";

        if (await _userManager.IsLockedOutAsync(user))
            return tooManyAttempts;

        if (await _userManager.CheckPasswordAsync(user, password))
        {
            EnsureSaved(await _userManager.ResetAccessFailedCountAsync(user));
            return null;
        }

        EnsureSaved(await _userManager.AccessFailedAsync(user));
        _logger.LogWarning("User {UserId} filled in a wrong current password.", user.Id);
        return await _userManager.IsLockedOutAsync(user) ? tooManyAttempts : "Your current password is not right.";
    }

    /// <summary>For changes that can only fail when the account was changed at the same time.</summary>
    private static void EnsureSaved(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Your account was just changed somewhere else. Try again.");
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

    /// <summary>A secret for a link, that nobody can guess.</summary>
    private static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static AccountDto ToDto(AppUser user) => new(user.Id, user.FirstName, user.LastName, user.Email!);
}
