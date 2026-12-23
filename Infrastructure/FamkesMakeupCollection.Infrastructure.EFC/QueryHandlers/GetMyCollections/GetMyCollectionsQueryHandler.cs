using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyCollections;

public class GetMyCollectionsQueryHandler : IQueryHandler<GetMyCollectionsQuery, IReadOnlyList<GetMyCollectionsQueryReply>>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public GetMyCollectionsQueryHandler(MakeupCollectionDbContext dbContext, IAccountService accounts, IUserContext userContext)
    {
        _dbContext = dbContext;
        _accounts = accounts;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<GetMyCollectionsQueryReply>> HandleAsync(GetMyCollectionsQuery query, CancellationToken ct = default)
    {
        var userId = _userContext.UserId;

        var shared = await _dbContext.CollectionMembers
            .Where(m => m.UserId.ToUpper() == userId.ToUpper())
            .Select(m => new { m.MakeupCollection.Owner, m.Role })
            .ToListAsync(ct);

        var accounts = (await _accounts.GetAccountsAsync([userId, .. shared.Select(c => c.Owner)], ct))
            .ToDictionary(account => account.UserId, StringComparer.OrdinalIgnoreCase);

        GetMyCollectionsQueryReply ToReply(string owner, CollectionRole role) => new()
        {
            // As the accounts write it: collections store it in upper case.
            Key = accounts.GetValueOrDefault(owner)?.UserId ?? owner,
            OwnerName = accounts.GetValueOrDefault(owner)?.DisplayName ?? "Somebody without an account",
            Role = role
        };

        return
        [
            // Theirs is always there, also before anything is in it.
            ToReply(userId, CollectionRole.Owner),
            .. shared.Select(c => ToReply(c.Owner, c.Role)).OrderBy(c => c.OwnerName, StringComparer.CurrentCultureIgnoreCase)
        ];
    }
}
