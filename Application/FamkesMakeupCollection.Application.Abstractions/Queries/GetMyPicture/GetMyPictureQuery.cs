using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;

/// <summary>A picture the owner took of an item in the signed-in user's collection, or in one that is shared with them. Empty when there is no such picture.</summary>
public record GetMyPictureQuery : IQuery<GetMyPictureQueryReply?>
{
    public required CollectionItemType ItemType { get; init; }
    public required Guid ItemKey { get; init; }
    public required Guid PictureKey { get; init; }
}
