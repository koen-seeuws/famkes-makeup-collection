using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenInvite;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetOpenInvite;

/// <summary>Runs for someone who is not signed in yet: the invite token is the authorization.</summary>
public sealed class GetOpenInviteQueryHandler : IQueryHandler<GetOpenInviteQuery, GetOpenInviteQueryReply?>
{
    private readonly AccountsDbContext _db;
    private readonly TimeProvider _time;
    private readonly ILogger<GetOpenInviteQueryHandler> _logger;

    public GetOpenInviteQueryHandler(AccountsDbContext db, TimeProvider time, ILogger<GetOpenInviteQueryHandler> logger)
    {
        _db = db;
        _time = time;
        _logger = logger;
    }

    public async Task<GetOpenInviteQueryReply?> HandleAsync(GetOpenInviteQuery query, CancellationToken ct = default)
    {
        var hash = Invite.HashToken(query.Token);
        var now = _time.GetUtcNow().UtcDateTime;

        var invite = await _db.Invites
            .Where(i => i.TokenHash == hash && i.RedeemedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .Select(i => new GetOpenInviteQueryReply { GrantsAdmin = i.GrantsAdmin, Email = i.Email })
            .SingleOrDefaultAsync(ct);

        if (invite is null)
            _logger.LogInformation("Someone opened an invite link that is invalid, has expired or has already been used.");

        return invite;
    }
}
