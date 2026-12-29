using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns tool requests into commands, and tool DTOs into responses.</summary>
internal static class ToolMappings
{
    public static AddToolCommand ToCommand(this AddToolRequest request, string? collectionKey, IReadOnlyList<byte[]> pictures) => new()
    {
        CollectionKey = collectionKey,
        Name = request.Name,
        Type = request.Type.Map<Domain.ToolType>(),
        Brand = request.Brand,
        Model = request.Model,
        Colour = request.Colour,
        Quantity = request.Quantity,
        Condition = request.Condition.Map<Domain.ItemCondition>(),
        Status = request.Status.Map<Domain.CollectionStatus>(),
        PurchaseDate = request.PurchaseDate,
        RetailPrice = request.RetailPrice,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>(),
        Notes = request.Notes,
        ThumbnailUrl = request.ThumbnailUrl,
        Pictures = pictures,
        ThumbnailPictureIndex = request.ThumbnailPictureIndex
    };

    public static UpdateToolCommand ToCommand(this UpdateToolRequest request, Guid key, IReadOnlyList<byte[]> addedPictures) => new()
    {
        Key = key,
        Name = request.Name,
        Type = request.Type.Map<Domain.ToolType>(),
        Brand = request.Brand,
        Model = request.Model,
        Colour = request.Colour,
        Quantity = request.Quantity,
        Condition = request.Condition.Map<Domain.ItemCondition>(),
        Status = request.Status.Map<Domain.CollectionStatus>(),
        PurchaseDate = request.PurchaseDate,
        RetailPrice = request.RetailPrice,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>(),
        Notes = request.Notes,
        ThumbnailUrl = request.ThumbnailUrl,
        Pictures = request.Pictures.ToPictureChanges(addedPictures)
    };

    public static AcquireToolCommand ToAcquireToolCommand(this AcquireItemRequest request, Guid key) => new()
    {
        Key = key,
        PurchaseDate = request.PurchaseDate,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>()
    };

    public static GetMyToolsResponse ToResponse(this GetMyToolsQueryReply tool) => new()
    {
        Key = tool.Key,
        Name = tool.Name,
        Type = tool.Type.Map<ToolType>(),
        Brand = tool.Brand,
        Model = tool.Model,
        Colour = tool.Colour,
        Quantity = tool.Quantity,
        Condition = tool.Condition.Map<ItemCondition>(),
        Status = tool.Status.Map<CollectionStatus>(),
        PurchaseDate = tool.PurchaseDate,
        RetailPrice = tool.RetailPrice,
        PurchasePrice = tool.PurchasePrice,
        PurchaseOrigin = tool.PurchaseOrigin?.Map<PurchaseOrigin>(),
        AddedAt = tool.AddedAt,
        Notes = tool.Notes,
        ThumbnailUrl = tool.ThumbnailUrl,
        PictureKeys = tool.PictureKeys,
        ThumbnailPictureKey = tool.ThumbnailPictureKey
    };
}
