using Microsoft.AspNetCore.Components;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Shared;

public partial class ProductCardGrid
{
    [Parameter, EditorRequired] public IEnumerable<GetMyProductsResponse> Products { get; set; } = [];

    /// <summary>Marks wishlist items; off on pages that only show the wishlist.</summary>
    [Parameter] public bool ShowStatus { get; set; } = true;

    [Parameter] public string? Class { get; set; }

    [Parameter] public EventCallback<GetMyProductsResponse> OnOpen { get; set; }
    [Parameter] public EventCallback<GetMyProductsResponse> OnDelete { get; set; }
    [Parameter] public EventCallback<GetMyProductsResponse> OnAcquire { get; set; }

    /// <summary>"Brand · Shade", leaving out the shade when there is none.</summary>
    private static string Subtitle(GetMyProductsResponse product) =>
        string.IsNullOrWhiteSpace(product.Shade) ? product.Brand : $"{product.Brand} · {product.Shade}";
}
