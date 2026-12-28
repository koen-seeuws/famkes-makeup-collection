using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns product requests into commands, and product DTOs into responses.</summary>
internal static class ProductMappings
{
    public static AddProductCommand ToCommand(this AddProductRequest request, string? collectionKey, IReadOnlyList<byte[]> pictures) => new()
    {
        CollectionKey = collectionKey,
        Name = request.Name,
        Brand = request.Brand,
        Category = request.Category.Map<Domain.ProductCategory>(),
        Type = request.Type,
        Line = request.Line,
        ColourFamilyKey = request.ColourFamilyKey,
        Shade = request.Shade,
        FinishKey = request.FinishKey,
        Edition = request.Edition,
        Size = request.Size,
        LabelKeys = request.LabelKeys,
        Barcode = request.Barcode,
        Quantity = request.Quantity,
        Status = request.Status.Map<Domain.CollectionStatus>(),
        UsageStatus = request.UsageStatus?.Map<Domain.UsageStatus>(),
        OpenedOn = request.OpenedOn,
        PeriodAfterOpeningMonths = request.PeriodAfterOpeningMonths,
        ExpiresOn = request.ExpiresOn,
        PurchaseDate = request.PurchaseDate,
        RetailPrice = request.RetailPrice,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>(),
        Notes = request.Notes,
        ThumbnailUrl = request.ThumbnailUrl,
        Pictures = pictures,
        ThumbnailPictureIndex = request.ThumbnailPictureIndex
    };

    public static UpdateProductCommand ToCommand(this UpdateProductRequest request, Guid key, IReadOnlyList<byte[]> addedPictures) => new()
    {
        Key = key,
        Name = request.Name,
        Brand = request.Brand,
        Category = request.Category.Map<Domain.ProductCategory>(),
        Type = request.Type,
        Line = request.Line,
        ColourFamilyKey = request.ColourFamilyKey,
        Shade = request.Shade,
        FinishKey = request.FinishKey,
        Edition = request.Edition,
        Size = request.Size,
        LabelKeys = request.LabelKeys,
        Barcode = request.Barcode,
        Quantity = request.Quantity,
        Status = request.Status.Map<Domain.CollectionStatus>(),
        UsageStatus = request.UsageStatus?.Map<Domain.UsageStatus>(),
        OpenedOn = request.OpenedOn,
        PeriodAfterOpeningMonths = request.PeriodAfterOpeningMonths,
        ExpiresOn = request.ExpiresOn,
        PurchaseDate = request.PurchaseDate,
        RetailPrice = request.RetailPrice,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>(),
        Notes = request.Notes,
        ThumbnailUrl = request.ThumbnailUrl,
        Pictures = request.Pictures.ToPictureChanges(addedPictures)
    };

    public static AcquireProductCommand ToAcquireProductCommand(this AcquireItemRequest request, Guid key) => new()
    {
        Key = key,
        PurchaseDate = request.PurchaseDate,
        PurchasePrice = request.PurchasePrice,
        PurchaseOrigin = request.PurchaseOrigin?.Map<Domain.PurchaseOrigin>()
    };

    public static SubmitProductBarcodeCommand ToCommand(this SubmitProductBarcodeRequest request) => new()
    {
        Barcode = request.Barcode,
        Name = request.Name,
        Brand = request.Brand
    };

    public static GetMyProductsResponse ToResponse(this GetMyProductsQueryReply product) => new()
    {
        Key = product.Key,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category.Map<ProductCategory>(),
        Type = product.Type,
        Line = product.Line,
        ColourFamily = product.ColourFamily?.ToResponse(),
        Shade = product.Shade,
        Finish = product.Finish?.ToResponse(),
        Edition = product.Edition,
        Size = product.Size,
        Labels = product.Labels.Select(label => label.ToResponse()).ToList(),
        Barcode = product.Barcode,
        Quantity = product.Quantity,
        Status = product.Status.Map<CollectionStatus>(),
        UsageStatus = product.UsageStatus?.Map<UsageStatus>(),
        OpenedOn = product.OpenedOn,
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        ExpiresOn = product.ExpiresOn,
        PurchaseDate = product.PurchaseDate,
        RetailPrice = product.RetailPrice,
        PurchasePrice = product.PurchasePrice,
        PurchaseOrigin = product.PurchaseOrigin?.Map<PurchaseOrigin>(),
        AddedAt = product.AddedAt,
        Notes = product.Notes,
        ThumbnailUrl = product.ThumbnailUrl,
        UseBy = product.UseBy,
        PictureKeys = product.PictureKeys,
        ThumbnailPictureKey = product.ThumbnailPictureKey
    };

    private static GetMyProductsResponse.FinishResponse ToResponse(this GetMyProductsQueryReply.FinishReply finish) => new()
    {
        Key = finish.Key,
        Name = finish.Name
    };

    private static GetMyProductsResponse.ColourFamilyResponse ToResponse(this GetMyProductsQueryReply.ColourFamilyReply colourFamily) => new()
    {
        Key = colourFamily.Key,
        Name = colourFamily.Name
    };

    private static GetMyProductsResponse.LabelResponse ToResponse(this GetMyProductsQueryReply.LabelReply label) => new()
    {
        Key = label.Key,
        Name = label.Name
    };

    public static FindProductByBarcodeResponse ToResponse(this FindProductByBarcodeQueryReply product) => new()
    {
        Barcode = product.Barcode,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category?.Map<ProductCategory>(),
        Type = product.Type,
        Labels = product.Labels,
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        ThumbnailUrl = product.ThumbnailUrl
    };

    public static SearchCatalogProductsResponse ToResponse(this SearchCatalogProductsQueryReply product) => new()
    {
        Barcode = product.Barcode,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category?.Map<ProductCategory>(),
        Type = product.Type,
        Size = product.Size,
        Labels = product.Labels,
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        PreviewUrl = product.PreviewUrl,
        ThumbnailUrl = product.ThumbnailUrl
    };

    public static SearchMakeupApiProductsResponse ToResponse(this SearchMakeupApiProductsQueryReply product) => new()
    {
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category?.Map<ProductCategory>(),
        Type = product.Type,
        Labels = product.Labels,
        ThumbnailUrl = product.ThumbnailUrl
    };
}
