using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailChange;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetOpenEmailChange;

public sealed class GetOpenEmailChangeQueryHandler : IQueryHandler<GetOpenEmailChangeQuery, GetOpenEmailChangeQueryReply?>
{
    private readonly AccountsDbContext _db;
    private readonly IUserContext _userContext;
    private readonly TimeProvider _time;
    private readonly ILogger<GetOpenEmailChangeQueryHandler> _logger;

    public GetOpenEmailChangeQueryHandler(AccountsDbContext db, IUserContext userContext, TimeProvider time,
        ILogger<GetOpenEmailChangeQueryHandler> logger)
    {
        _db = db;
        _userContext = userContext;
        _time = time;
        _logger = logger;
    }

    public async Task<GetOpenEmailChangeQueryReply?> HandleAsync(GetOpenEmailChangeQuery query, CancellationToken ct = default)
    {
        var userId = _userContext.UserId;
        var hash = Invite.HashToken(query.Token);
        var now = _time.GetUtcNow().UtcDateTime;

        var change = await _db.EmailChanges
            .Where(c => c.TokenHash == hash && c.UserId == userId && c.ExpiresAt > now)
            .Select(c => new GetOpenEmailChangeQueryReply { Email = c.Email })
            .SingleOrDefaultAsync(ct);

        if (change is null)
            _logger.LogInformation("User {UserId} opened a link to confirm a new email address that is invalid, has expired, has already been used or is not theirs.",
                userId);

        return change;
    }
}
