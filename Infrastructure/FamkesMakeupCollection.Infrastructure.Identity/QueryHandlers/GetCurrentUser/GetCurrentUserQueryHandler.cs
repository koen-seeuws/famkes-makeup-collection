using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCurrentUser;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler : IQueryHandler<GetCurrentUserQuery, GetCurrentUserQueryReply>
{
    private readonly AccountsDbContext _db;
    private readonly IUserContext _userContext;

    public GetCurrentUserQueryHandler(AccountsDbContext db, IUserContext userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    public async Task<GetCurrentUserQueryReply> HandleAsync(GetCurrentUserQuery query, CancellationToken ct = default)
    {
        var userId = _userContext.UserId;
        var isAdmin = _userContext.IsAdmin;

        return await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new GetCurrentUserQueryReply
            {
                UserId = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email!,
                IsAdmin = isAdmin,
                CapitaliseNames = u.CapitaliseNames
            })
            .SingleOrDefaultAsync(ct)
            ?? throw new UnauthorizedAccessException("Your account no longer exists.");
    }
}
