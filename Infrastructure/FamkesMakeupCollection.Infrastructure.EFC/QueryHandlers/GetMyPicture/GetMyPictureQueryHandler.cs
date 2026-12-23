using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyPicture;

public class GetMyPictureQueryHandler : IQueryHandler<GetMyPictureQuery, GetMyPictureQueryReply?>
{
    private readonly MakeupCollectionDbContext _dbContext;
    private readonly IPictureStorageService _pictureStorage;
    private readonly IUserContext _userContext;
    private readonly ILogger<GetMyPictureQueryHandler> _logger;

    public GetMyPictureQueryHandler(MakeupCollectionDbContext dbContext, IPictureStorageService pictureStorage, IUserContext userContext,
        ILogger<GetMyPictureQueryHandler> logger)
    {
        _dbContext = dbContext;
        _pictureStorage = pictureStorage;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task<GetMyPictureQueryReply?> HandleAsync(GetMyPictureQuery query, CancellationToken ct = default)
    {
        // Only pictures in the user's own collection, or in one that is shared with them, are looked up in the storage.
        if (await FindAsync(query, ct) is not { } picture)
            return null;

        var location = new PictureLocation(picture.CollectionId, query.ItemType, query.ItemKey, query.PictureKey);
        var content = await _pictureStorage.DownloadAsync(location, ct);

        if (content is null)
        {
            // Should not happen: e.g. the storage was moved or restored without its pictures.
            _logger.LogWarning("The image of picture {PictureKey} of {ItemType} {ItemKey} is missing from the picture storage.",
                query.PictureKey, query.ItemType, query.ItemKey);
            return null;
        }

        return new GetMyPictureQueryReply { Content = content, ContentType = picture.ContentType };
    }

    private async Task<StoredPicture?> FindAsync(GetMyPictureQuery query, CancellationToken ct)
    {
        var userId = _userContext.UserId;

        var pictures = query.ItemType switch
        {
            CollectionItemType.Product => _dbContext.ProductPictures
                .Where(p => p.Key == query.PictureKey && p.Product.Key == query.ItemKey
                    && (p.Product.MakeupCollection.Owner.ToUpper() == userId.ToUpper()
                        || p.Product.MakeupCollection.Members.Any(m => m.UserId.ToUpper() == userId.ToUpper())))
                .Select(p => new StoredPicture(p.Product.MakeupCollection.Owner, p.ContentType)),
            CollectionItemType.Tool => _dbContext.ToolPictures
                .Where(p => p.Key == query.PictureKey && p.Tool.Key == query.ItemKey
                    && (p.Tool.MakeupCollection.Owner.ToUpper() == userId.ToUpper()
                        || p.Tool.MakeupCollection.Members.Any(m => m.UserId.ToUpper() == userId.ToUpper())))
                .Select(p => new StoredPicture(p.Tool.MakeupCollection.Owner, p.ContentType)),
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.ItemType, "Unknown item type.")
        };

        return await pictures.FirstOrDefaultAsync(ct);
    }

    private sealed record StoredPicture(string CollectionId, string ContentType);
}
