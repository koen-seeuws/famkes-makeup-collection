using System.Globalization;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

public partial class Dashboard : IDisposable
{
    [Inject] private CollectionApiService CollectionApi { get; set; } = default!;
    [Inject] private ColourFamiliesApiService ColourFamiliesApi { get; set; } = default!;
    [Inject] private LabelsApiService LabelsApi { get; set; } = default!;
    [Inject] private FinishesApiService FinishesApi { get; set; } = default!;
    [Inject] private CurrentUser CurrentUser { get; set; } = default!;
    [Inject] private OpenCollection Collection { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Dashboard> Logger { get; set; } = default!;

    /// <summary>The brands with the most products are shown first; the rest only when the user asks for them.</summary>
    private const int MaxBrands = 10;

    private bool _showAllBrands;

    private GetMyCollectionSummaryResponse? _summary;

    private bool _failed;

    /// <summary>The categories of the owned products, the biggest first.</summary>
    private IReadOnlyList<(ProductCategory Category, int Count)> _categories = [];

    private bool IsEmpty => _summary is { OwnedProducts: 0, WishlistProducts: 0, OwnedTools: 0, WishlistTools: 0 };

    /// <summary>Not for somebody who may not see prices.</summary>
    private bool ShowsTotal => _summary!.TotalSpent is not null;

    /// <summary>On a wide screen the figures fill one row, with or without the total.</summary>
    private int StatWidth => ShowsTotal ? 3 : 4;

    /// <summary>"of 12 brands", when there are any.</summary>
    private string? ProductsDetail =>
        _summary!.Brands.Count(b => b.OwnedProducts > 0) is > 0 and var brands ? $"of {DisplayNames.Count(brands, "brand")}" : null;

    /// <summary>"2 products, 1 tool".</summary>
    private string WishlistDetail =>
        $"{DisplayNames.Products(_summary!.WishlistProducts)}, {DisplayNames.Tools(_summary.WishlistTools)}";

    /// <summary>The owned products that have a usage status; the others are not tracked.</summary>
    private int TrackedProducts => _summary!.OwnedProductsByUsageStatus.Values.Sum();

    /// <summary>A bar of the category chart; leaves room for the number at its end.</summary>
    private static string BarStyle(double percentage) =>
        $"width: calc((100% - 40px) * {(percentage / 100).ToString("0.###", CultureInfo.InvariantCulture)}); min-width: 4px; height: 14px; "
        + "border-radius: 0 4px 4px 0; background: var(--mud-palette-primary)";

    protected override async Task OnInitializedAsync()
    {
        CurrentUser.Changed += OnUserChanged;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!CurrentUser.IsSignedIn)
        {
            _summary = null;
            return;
        }

        _failed = false;
        try
        {
            _summary = await CollectionApi.GetMyCollectionSummaryAsync();
            _categories = _summary.OwnedProductsByCategory
                .Where(c => c.Value > 0)
                .OrderByDescending(c => c.Value)
                .ThenBy(c => c.Key)
                .Select(c => (c.Key, c.Value))
                .ToList();
        }
        catch (KeyNotFoundException) when (!Collection.IsOwn)
        {
            _failed = true;
            Collection.CheckAccess();
        }
        catch (Exception ex)
        {
            _failed = true;
            Logger.LogError(ex, "Could not load the collection.");
            Snackbar.Add($"Could not load the collection: {ex.Message}", Severity.Error);
        }
    }

    private async Task AddProductAsync()
    {
        var colourFamilies = await LoadForFormAsync(() => ColourFamiliesApi.GetMyColourFamiliesAsync());
        var labels = await LoadForFormAsync(() => LabelsApi.GetMyLabelsAsync());
        var finishes = await LoadForFormAsync(() => FinishesApi.GetMyFinishesAsync());
        var pictures = ItemPicturesModel.ForNew(CollectionItemType.Product);
        var parameters = new DialogParameters<ProductDialog>
        {
            { d => d.Model, ProductFormModel.ForNew(CollectionStatus.Owned) },
            { d => d.Pictures, pictures },
            { d => d.ColourFamilies, colourFamilies },
            { d => d.Labels, labels },
            { d => d.Finishes, finishes },
            { d => d.OnSaved, EventCallback.Factory.Create(this, LoadAsync) }
        };
        await DialogService.ShowAsync<ProductDialog>("Add product", parameters, FormDialogBase.OptionsFor(pictures));
    }

    /// <returns>Empty when it could not be loaded: the form then says so, and can still be filled in.</returns>
    private async Task<IReadOnlyList<T>?> LoadForFormAsync<T>(Func<Task<IReadOnlyList<T>>> load)
    {
        try
        {
            return await load();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not load what to choose from in the form of a product.");
            return null;
        }
    }

    private void OnUserChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });

    public void Dispose() => CurrentUser.Changed -= OnUserChanged;
}
