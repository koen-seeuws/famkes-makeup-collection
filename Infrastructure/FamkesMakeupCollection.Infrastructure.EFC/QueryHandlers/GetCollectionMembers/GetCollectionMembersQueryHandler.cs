using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetCollectionMembers;

public class GetCollectionMembersQueryHandler : IQueryHandler<GetCollectionMembersQuery, IReadOnlyList<GetCollectionMembersQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public GetCollectionMembersQueryHandler(MakeupCollectionDbContext dbContext, IAccountService accounts, IUserContext userContext)
    {
        _dbContext = dbContext;
        _accounts = accounts;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<GetCollectionMembersQueryReply>> HandleAsync(GetCollectionMembersQuery query, CancellationToken ct = default)
    {
        // Always their own collection, so only the owner sees who it is shared with.
        var owner = _userContext.UserId;

        var members = await _dbContext.CollectionMembers
            .Where(m => m.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            .OrderBy(m => m.Id)
            .Select(m => new { m.UserId, m.Role })
            .ToListAsync(ct);

        var accounts = (await _accounts.GetAccountsAsync(members.ConvertAll(m => m.UserId), ct))
            .ToDictionary(account => account.UserId, StringComparer.OrdinalIgnoreCase);

        return members.ConvertAll(m =>
        {
            var account = accounts.GetValueOrDefault(m.UserId);
            return new GetCollectionMembersQueryReply
            {
                UserId = m.UserId,
                Name = account?.DisplayName,
                Email = account?.Email,
                Role = m.Role
            };
        });
    }
}
