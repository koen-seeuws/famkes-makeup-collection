using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetInvites;

public sealed class GetInvitesQueryHandler : IQueryHandler<GetInvitesQuery, IReadOnlyList<GetInvitesQueryReply>>
{
    private readonly AccountsDbContext _db;
    private readonly IUserContext _userContext;
    private readonly TimeProvider _time;

    public GetInvitesQueryHandler(AccountsDbContext db, IUserContext userContext, TimeProvider time)
    {
        _db = db;
        _userContext = userContext;
        _time = time;
    }

    public async Task<IReadOnlyList<GetInvitesQueryReply>> HandleAsync(GetInvitesQuery query, CancellationToken ct = default)
    {
        _userContext.EnsureAdmin();

        var now = _time.GetUtcNow().UtcDateTime;
        var invites = await _db.Invites.AsNoTracking().OrderByDescending(i => i.Id).ToListAsync(ct);

        return invites.Select(i => new GetInvitesQueryReply
            {
                Id = i.Id,
                Note = i.Note,
                Email = i.Email,
                GrantsAdmin = i.GrantsAdmin,
                CreatedBy = i.CreatedBy,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt,
                Status = i.GetStatus(now),
                RedeemedBy = i.RedeemedBy
            })
            .ToList();
    }
}
