using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

public partial class Wishlist : IDisposable
{
    [Inject] private ProductsApiService ProductsApi { get; set; } = default!;
    [Inject] private ToolsApiService ToolsApi { get; set; } = default!;
    [Inject] private ColourFamiliesApiService ColourFamiliesApi { get; set; } = default!;
    [Inject] private LabelsApiService LabelsApi { get; set; } = default!;
    [Inject] private FinishesApiService FinishesApi { get; set; } = default!;
    [Inject] private CurrentUser CurrentUser { get; set; } = default!;
    [Inject] private OpenCollection Collection { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Wishlist> Logger { get; set; } = default!;

    private IReadOnlyList<GetMyProductsResponse> _products = [];
    private IReadOnlyList<GetMyToolsResponse> _tools = [];

    /// <summary>The colour families to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyColourFamiliesResponse>? _colourFamilies;

    /// <summary>The labels to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyLabelsResponse>? _labels;

    /// <summary>The finishes to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyFinishesResponse>? _finishes;

    private bool _loading;

    /// <summary>Whether the wishlist could not be loaded, so it is not known whether anything is on it.</summary>
    private bool _failed;

    protected override async Task OnInitializedAsync()
    {
        CurrentUser.Changed += OnUserChanged;
        await LoadAsync();
    }

    protected override async Task LoadAsync()
    {
        if (!CurrentUser.IsSignedIn)
        {
            _products = [];
            _tools = [];
            _colourFamilies = null;
            _labels = null;
            _finishes = null;
            return;
        }

        _loading = true;
        _failed = false;
        try
        {
            // Nothing is shown before everything is there: the form of a product also needs all of this.
            var products = await ProductsApi.GetMyProductsAsync();
            var tools = await ToolsApi.GetMyToolsAsync();
            _colourFamilies = await ColourFamiliesApi.GetMyColourFamiliesAsync();
            _labels = await LabelsApi.GetMyLabelsAsync();
            _finishes = await FinishesApi.GetMyFinishesAsync();
            // Not in the order they were added, which is how they come: this decides between two with the same name.
            _products = products.OrderBy(p => p.Brand).ThenBy(p => p.Name).ToList();
            _tools = tools.ToList();
        }
        catch (KeyNotFoundException) when (!Collection.IsOwn)
        {
            _failed = true;
            Collection.CheckAccess();
        }
        catch (Exception ex)
        {
            _failed = true;
            Logger.LogError(ex, "Could not load the wishlist.");
            Snackbar.Add($"Could not load the wishlist: {ex.Message}", Severity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>The brands of the products and tools, suggested first when entering another one.</summary>
    private List<string> BrandsInUse() =>
        _products.Select(p => p.Brand)
            .Concat(_tools.Select(t => t.Brand).OfType<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    // ---- Products ----

    private Task WishForProductAsync() => ShowFormDialogAsync<ProductDialog>("Add product to wishlist",
        ProductFormModel.ForNew(CollectionStatus.Wishlist), ItemPicturesModel.ForNew(CollectionItemType.Product));

    private Task OpenProductAsync(GetMyProductsResponse product) => ShowFormDialogAsync<ProductDialog>(product.Name, ProductFormModel.From(product),
        ItemPicturesModel.From(product), () => DeleteProductAsync(product));

    private Task<bool> DeleteProductAsync(GetMyProductsResponse product) =>
        ExecuteAsync(() => ProductsApi.DeleteProductAsync(product.Key), $"'{product.Name}' deleted.");

    private async Task AcquireProductAsync(GetMyProductsResponse product)
    {
        if (await AcquireDialog.ShowAsync(DialogService, product.Name, product.RetailPrice) is not { } model)
            return;

        await ExecuteAsync(() => ProductsApi.AcquireProductAsync(product.Key, new AcquireItemRequest
        {
            PurchaseDate = DateOnly.FromDateTime(model.PurchaseDate ?? DateTime.Today),
            PurchasePrice = model.PurchasePrice,
            PurchaseOrigin = model.PurchaseOrigin
        }), $"'{product.Name}' is now part of the collection!");
        await LoadAsync();
    }

    // ---- Tools ----

    private Task WishForToolAsync() => ShowFormDialogAsync<ToolDialog>("Add tool to wishlist",
        new ToolFormModel { Status = CollectionStatus.Wishlist }, ItemPicturesModel.ForNew(CollectionItemType.Tool));

    private Task OpenToolAsync(GetMyToolsResponse tool) => ShowFormDialogAsync<ToolDialog>(tool.Name, ToolFormModel.From(tool),
        ItemPicturesModel.From(tool), () => DeleteToolAsync(tool));

    private Task<bool> DeleteToolAsync(GetMyToolsResponse tool) =>
        ExecuteAsync(() => ToolsApi.DeleteToolAsync(tool.Key), $"'{tool.Name}' deleted.");

    private async Task AcquireToolAsync(GetMyToolsResponse tool)
    {
        if (await AcquireDialog.ShowAsync(DialogService, tool.Name, tool.RetailPrice) is not { } model)
            return;

        await ExecuteAsync(() => ToolsApi.AcquireToolAsync(tool.Key, new AcquireItemRequest
        {
            PurchaseDate = DateOnly.FromDateTime(model.PurchaseDate ?? DateTime.Today),
            PurchasePrice = model.PurchasePrice,
            PurchaseOrigin = model.PurchaseOrigin
        }), $"'{tool.Name}' is now part of the collection!");
        await LoadAsync();
    }

    // ---- Helpers ----

    /// <summary>Shows a form; an existing item opens read-only.</summary>
    private Task ShowFormDialogAsync<TDialog>(string title, object model, ItemPicturesModel pictures,
        Func<Task<bool>>? onDelete = null)
        where TDialog : FormDialogBase
    {
        var parameters = new DialogParameters
        {
            { "Model", model },
            { "OnDuplicate", EventCallback.Factory.Create<ItemPicturesModel>(this, copies =>
                ShowFormDialogAsync<TDialog>($"Duplicate {pictures.ItemType.ToString().ToLowerInvariant()}", model, copies)) },
            { "ReadOnly", !pictures.IsNew },
            { "OnDelete", onDelete },
            { "Pictures", pictures },
            { "OnSaved", EventCallback.Factory.Create(this, () => ReloadAfterSavingAsync(pictures.ItemKey)) },
            { "Brands", BrandsInUse() }
        };
        if (typeof(TDialog) == typeof(ProductDialog))
        {
            parameters.Add(nameof(ProductDialog.ColourFamilies), _colourFamilies);
            parameters.Add(nameof(ProductDialog.Labels), _labels);
            parameters.Add(nameof(ProductDialog.Finishes), _finishes);
        }

        return DialogService.ShowAsync<TDialog>(title, parameters, FormDialogBase.OptionsFor(pictures));
    }

    /// <returns>Whether it worked, or the item no longer exists. Otherwise it can be tried again.</returns>
    private async Task<bool> ExecuteAsync(Func<Task> call, string successMessage)
    {
        try
        {
            await call();
            Snackbar.Add(successMessage, Severity.Success);
            return true;
        }
        catch (KeyNotFoundException)
        {
            Snackbar.Add("That item no longer exists.", Severity.Warning);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change a wishlist item.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        return false;
    }

    private IEnumerable<GetMyProductsResponse> WishedProducts =>
        _products.Where(p => p.Status == CollectionStatus.Wishlist).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);

    private IEnumerable<GetMyToolsResponse> WishedTools =>
        _tools.Where(t => t.Status == CollectionStatus.Wishlist).OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase);

    private void OnUserChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });

    public void Dispose() => CurrentUser.Changed -= OnUserChanged;
}
