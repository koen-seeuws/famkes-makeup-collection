using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailConfirmation;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetOpenEmailConfirmation;

/// <summary>Runs for someone who has no account yet: the token from the email is the authorization.</summary>
public sealed class GetOpenEmailConfirmationQueryHandler
    : IQueryHandler<GetOpenEmailConfirmationQuery, GetOpenEmailConfirmationQueryReply?>
{
    private readonly AccountsDbContext _db;
    private readonly TimeProvider _time;
    private readonly ILogger<GetOpenEmailConfirmationQueryHandler> _logger;

    public GetOpenEmailConfirmationQueryHandler(AccountsDbContext db, TimeProvider time,
        ILogger<GetOpenEmailConfirmationQueryHandler> logger)
    {
        _db = db;
        _time = time;
        _logger = logger;
    }

    public async Task<GetOpenEmailConfirmationQueryReply?> HandleAsync(GetOpenEmailConfirmationQuery query, CancellationToken ct = default)
    {
        var hash = Invite.HashToken(query.Token);
        var now = _time.GetUtcNow().UtcDateTime;

        var confirmation = await _db.Invites
            .Where(i => i.RedeemedAt == null && i.RevokedAt == null
                        && i.Registration!.TokenHash == hash && i.Registration.ExpiresAt > now)
            .Select(i => new GetOpenEmailConfirmationQueryReply { Email = i.Registration!.Email })
            .SingleOrDefaultAsync(ct);

        if (confirmation is null)
            _logger.LogInformation("Someone opened a link to confirm an email address that is invalid, has expired or has already been used.");

        return confirmation;
    }
}
