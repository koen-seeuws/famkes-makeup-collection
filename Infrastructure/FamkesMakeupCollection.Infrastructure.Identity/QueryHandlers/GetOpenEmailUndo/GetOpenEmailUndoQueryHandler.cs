using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailUndo;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetOpenEmailUndo;

/// <summary>Runs for someone who can't sign in: the token from the email is the authorization.</summary>
public sealed class GetOpenEmailUndoQueryHandler : IQueryHandler<GetOpenEmailUndoQuery, GetOpenEmailUndoQueryReply?>
{
    private readonly AccountsDbContext _db;
    private readonly TimeProvider _time;
    private readonly ILogger<GetOpenEmailUndoQueryHandler> _logger;

    public GetOpenEmailUndoQueryHandler(AccountsDbContext db, TimeProvider time, ILogger<GetOpenEmailUndoQueryHandler> logger)
    {
        _db = db;
        _time = time;
        _logger = logger;
    }

    public async Task<GetOpenEmailUndoQueryReply?> HandleAsync(GetOpenEmailUndoQuery query, CancellationToken ct = default)
    {
        var hash = Invite.HashToken(query.Token);
        var now = _time.GetUtcNow().UtcDateTime;

        var undo = await _db.PreviousEmails
            .Where(p => p.TokenHash == hash && p.ExpiresAt > now)
            .Select(p => new GetOpenEmailUndoQueryReply { Email = p.Email })
            .SingleOrDefaultAsync(ct);

        if (undo is null)
            _logger.LogInformation("Someone opened a link to put an old email address back that is invalid, has expired or has already been used.");

        return undo;
    }
}
