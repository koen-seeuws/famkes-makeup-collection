using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Server.Api;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The products in the signed-in user's collection and wishlist, or in one that is shared with them (<c>?collection=</c>), and finding products in the external catalogs.</summary>
[ApiController]
[Authorize]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public ProductsController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet]
    public async Task<IReadOnlyList<GetMyProductsResponse>> GetMyProducts([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyProductsQuery { CollectionKey = collectionKey }, cancellationToken)).Select(product => product.ToResponse()).ToList();

    /// <summary>Adds a product, with its pictures.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ItemUpload.MaxRequestBytes)]
    public async Task<AddItemResponse> AddProduct([FromJsonPart(ItemUpload.ItemPart)] AddProductRequest request,
        [FromForm(Name = ItemUpload.PicturesPart)] List<IFormFile>? pictures, [FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken)
    {
        var added = await _dispatcher.SendAsync(request.ToCommand(collectionKey, await pictures.ReadAllAsync(cancellationToken)), cancellationToken);
        return new AddItemResponse { Key = added.Key };
    }

    /// <summary>Changes a product and its pictures.</summary>
    [HttpPut("{key:guid}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ItemUpload.MaxRequestBytes)]
    public async Task<IActionResult> UpdateProduct(Guid key, [FromJsonPart(ItemUpload.ItemPart)] UpdateProductRequest request,
        [FromForm(Name = ItemUpload.PicturesPart)] List<IFormFile>? pictures, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(key, await pictures.ReadAllAsync(cancellationToken)), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{key:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid key, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new DeleteProductCommand { Key = key }, cancellationToken);
        return NoContent();
    }

    [HttpPost("{key:guid}/acquire")]
    public async Task<IActionResult> AcquireProduct(Guid key, AcquireItemRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToAcquireProductCommand(key), cancellationToken);
        return NoContent();
    }

    /// <summary>The product with this barcode, as the catalog (INCI API) knows it; 204 No Content when the barcode is unknown.</summary>
    /// <remarks>Replies 503 Service Unavailable when INCI API is not configured, could not be reached or has no lookups left.</remarks>
    [HttpGet("barcodes/{barcode}")]
    public async Task<FindProductByBarcodeResponse?> FindProductByBarcode(string barcode, CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new FindProductByBarcodeQuery { Barcode = barcode }, cancellationToken))?.ToResponse();

    /// <summary>The products that match the search, a name or a barcode, as the catalog (Open Beauty Facts) knows them.</summary>
    /// <remarks>Replies 503 Service Unavailable when Open Beauty Facts could not be reached or is too busy.</remarks>
    [HttpGet("catalog")]
    public async Task<IReadOnlyList<SearchCatalogProductsResponse>> SearchCatalogProducts([FromQuery] string search, CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new SearchCatalogProductsQuery { Search = search }, cancellationToken)).Select(product => product.ToResponse()).ToList();

    /// <summary>The products whose name, brand and type match the search, as Makeup API knows them.</summary>
    /// <remarks>Replies 503 Service Unavailable when Makeup API could not be reached.</remarks>
    [HttpGet("catalog/makeup-api")]
    public async Task<IReadOnlyList<SearchMakeupApiProductsResponse>> SearchMakeupApiProducts([FromQuery] string search, CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new SearchMakeupApiProductsQuery { Search = search }, cancellationToken)).Select(product => product.ToResponse()).ToList();

    /// <summary>Suggests a product to the catalog (INCI API) whose barcode it does not know yet.</summary>
    [HttpPost("barcodes")]
    public async Task<IActionResult> SubmitProductBarcode(SubmitProductBarcodeRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(), cancellationToken);
        return NoContent();
    }
}
