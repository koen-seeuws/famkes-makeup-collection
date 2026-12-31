using Microsoft.AspNetCore.Components;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>ProductsController</c> (<c>api/products</c>).</summary>
public sealed class ProductsApiService(HttpClient http, NavigationManager navigation, OpenCollection collection)
    : ApiServiceBase(http, navigation)
{
    /// <summary>The products in the open collection.</summary>
    public Task<IReadOnlyList<GetMyProductsResponse>> GetMyProductsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GetMyProductsResponse>>(collection.Link("api/products"), cancellationToken);

    /// <summary>Adds it to the open collection.</summary>
    public Task<AddItemResponse> AddProductAsync(AddProductRequest request, IReadOnlyList<NewPicture> pictures, CancellationToken cancellationToken = default) =>
        PostWithPicturesAsync<AddProductRequest, AddItemResponse>(collection.Link("api/products"), request, pictures, cancellationToken);

    public Task UpdateProductAsync(Guid key, UpdateProductRequest request, IReadOnlyList<NewPicture> pictures,
        CancellationToken cancellationToken = default) =>
        PutWithPicturesAsync($"api/products/{key}", request, pictures, cancellationToken);

    public Task DeleteProductAsync(Guid key, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/products/{key}", cancellationToken);

    public Task AcquireProductAsync(Guid key, AcquireItemRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"api/products/{key}/acquire", request, cancellationToken);

    /// <summary>The product with this barcode in the catalog (INCI API); <c>null</c> when the catalog doesn't know it.</summary>
    /// <exception cref="ServiceUnavailableException">The catalog can't be asked right now; the message says why.</exception>
    public Task<FindProductByBarcodeResponse?> FindProductByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) =>
        GetOrDefaultAsync<FindProductByBarcodeResponse>($"api/products/barcodes/{Escape(barcode)}", cancellationToken);

    /// <summary>The products in the catalog (Open Beauty Facts) that match a name or a barcode.</summary>
    /// <exception cref="ServiceUnavailableException">The catalog can't be asked right now; the message says why.</exception>
    public Task<IReadOnlyList<SearchCatalogProductsResponse>> SearchCatalogProductsAsync(string search, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SearchCatalogProductsResponse>>($"api/products/catalog?search={Escape(search)}", cancellationToken);

    /// <summary>The products on Makeup API whose name, brand and type match the search.</summary>
    /// <exception cref="ServiceUnavailableException">Makeup API can't be asked right now; the message says why.</exception>
    public Task<IReadOnlyList<SearchMakeupApiProductsResponse>> SearchMakeupApiProductsAsync(string search, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SearchMakeupApiProductsResponse>>($"api/products/catalog/makeup-api?search={Escape(search)}", cancellationToken);

    /// <summary>Suggests a product the catalog (INCI API) does not know yet.</summary>
    /// <exception cref="ServiceUnavailableException">The catalog can't be reached or refused it; the message says why.</exception>
    public Task SubmitProductBarcodeAsync(SubmitProductBarcodeRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/products/barcodes", request, cancellationToken);
}
