using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetUsers;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetUsers;

public sealed class GetUsersQueryHandler : IQueryHandler<GetUsersQuery, IReadOnlyList<GetUsersQueryReply>>
{
    private readonly AccountsDbContext _db;
    private readonly IUserContext _userContext;

    public GetUsersQueryHandler(AccountsDbContext db, IUserContext userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<GetUsersQueryReply>> HandleAsync(GetUsersQuery query, CancellationToken ct = default)
    {
        _userContext.EnsureAdmin();

        var adminIds = _db.UserRoles
            .Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AccountRoles.Admin))
            .Select(ur => ur.UserId);

        return await _db.Users.AsNoTracking()
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new GetUsersQueryReply
            {
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email!,
                IsAdmin = adminIds.Contains(u.Id),
                CreatedAt = u.CreatedAt
            })
            .ToListAsync(ct);
    }
}
