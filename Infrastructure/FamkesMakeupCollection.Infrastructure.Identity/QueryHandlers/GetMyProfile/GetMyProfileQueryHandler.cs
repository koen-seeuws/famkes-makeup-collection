using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProfile;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetMyProfile;

public sealed class GetMyProfileQueryHandler : IQueryHandler<GetMyProfileQuery, GetMyProfileQueryReply>
{
    private readonly AccountsDbContext _db;
    private readonly IUserContext _userContext;
    private readonly IEmailService _emails;
    private readonly TimeProvider _time;

    public GetMyProfileQueryHandler(AccountsDbContext db, IUserContext userContext, IEmailService emails, TimeProvider time)
    {
        _db = db;
        _userContext = userContext;
        _emails = emails;
        _time = time;
    }

    public async Task<GetMyProfileQueryReply> HandleAsync(GetMyProfileQuery query, CancellationToken ct = default)
    {
        var userId = _userContext.UserId;
        var canChangeEmail = _emails.IsConfigured;
        var now = _time.GetUtcNow().UtcDateTime;

        return await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new GetMyProfileQueryReply
            {
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email!,
                UnconfirmedEmail = _db.EmailChanges
                    .Where(c => c.UserId == u.Id && c.ExpiresAt > now)
                    .Select(c => c.Email)
                    .SingleOrDefault(),
                CanChangeEmail = canChangeEmail,
                CapitaliseNames = u.CapitaliseNames
            })
            .SingleOrDefaultAsync(ct)
            ?? throw new UnauthorizedAccessException("Your account no longer exists.");
    }
}
