using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

public partial class Products : IDisposable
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
    [Inject] private ILogger<Products> Logger { get; set; } = default!;

    /// <summary>In the order they were added.</summary>
    private IReadOnlyList<GetMyProductsResponse> _products = [];

    /// <summary>The brands of the products and tools, suggested first when entering a product.</summary>
    private IReadOnlyList<string> _brands = [];

    /// <summary>The colour families to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyColourFamiliesResponse>? _colourFamilies;

    /// <summary>The labels to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyLabelsResponse>? _labels;

    /// <summary>The finishes to choose from when entering a product. Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyFinishesResponse>? _finishes;

    private bool _loading;

    /// <summary>Whether the products could not be loaded, so it is not known whether there are any.</summary>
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
            _brands = [];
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
            _products = products.ToList();
            _brands = _products.Select(p => p.Brand)
                .Concat(tools.Select(t => t.Brand).OfType<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Its last product may be gone, or have got another one.
            if (_colourFamilyFilter is { } colourFamily && ColourFamiliesInUse.All(inUse => inUse.Key != colourFamily))
                _colourFamilyFilter = null;

            // No product has them any more, so they can't be chosen, or switched off, either.
            var labelsInUse = LabelsInUse.Select(label => label.Key).ToList();
            _labelFilter = _labelFilter.Where(labelsInUse.Contains).ToList();
            if (_finishFilter is { } finish && FinishesInUse.All(inUse => inUse.Key != finish))
                _finishFilter = null;
        }
        catch (KeyNotFoundException) when (!Collection.IsOwn)
        {
            _failed = true;
            Collection.CheckAccess();
        }
        catch (Exception ex)
        {
            _failed = true;
            Logger.LogError(ex, "Could not load the products.");
            Snackbar.Add($"Could not load the products: {ex.Message}", Severity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    private Task AddProductAsync() => ShowProductDialogAsync("Add product", ProductFormModel.ForNew(CollectionStatus.Owned),
        ItemPicturesModel.ForNew(CollectionItemType.Product));

    private Task OpenProductAsync(GetMyProductsResponse product) => ShowProductDialogAsync(product.Name, ProductFormModel.From(product),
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

    /// <summary>Shows the product form; an existing product opens read-only, with its pictures.</summary>
    private Task ShowProductDialogAsync(string title, ProductFormModel model, ItemPicturesModel pictures,
        Func<Task<bool>>? onDelete = null)
    {
        var parameters = new DialogParameters<ProductDialog>
        {
            { d => d.Model, model },
            { d => d.OnDuplicate, EventCallback.Factory.Create<ItemPicturesModel>(this, copies => ShowProductDialogAsync("Duplicate product", model, copies)) },
            { d => d.ReadOnly, !pictures.IsNew },
            { d => d.OnDelete, onDelete },
            { d => d.Pictures, pictures },
            { d => d.OnSaved, EventCallback.Factory.Create(this, () => ReloadAfterSavingAsync(pictures.ItemKey)) },
            { d => d.Brands, _brands },
            { d => d.ColourFamilies, _colourFamilies },
            { d => d.Labels, _labels },
            { d => d.Finishes, _finishes }
        };
        return DialogService.ShowAsync<ProductDialog>(title, parameters, FormDialogBase.OptionsFor(pictures));
    }

    /// <returns>Whether it worked, or the product no longer exists. Otherwise it can be tried again.</returns>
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
            Snackbar.Add("That product no longer exists.", Severity.Warning);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change a product.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        return false;
    }

    // ---- Filters in the address, so other pages can link to part of the products ----

    [SupplyParameterFromQuery(Name = "search")] private string? SearchInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "status")] private string? StatusInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "brand")] private string? BrandInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "category")] private string? CategoryInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "colourFamily")] private string? ColourFamilyInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "usageStatus")] private string? UsageStatusInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "label")] private string? LabelInUrl { get; set; }
    [SupplyParameterFromQuery(Name = "finish")] private string? FinishInUrl { get; set; }

    /// <summary>The filters that were taken from the address the last time.</summary>
    private (string?, string?, string?, string?, string?, string?, string?, string?) _filtersInUrl;

    protected override void OnParametersSet()
    {
        // Only when the address changes: what the user chose on the page itself stays that way.
        var filtersInUrl = (SearchInUrl, StatusInUrl, BrandInUrl, CategoryInUrl, ColourFamilyInUrl, UsageStatusInUrl, LabelInUrl, FinishInUrl);
        if (filtersInUrl == _filtersInUrl)
            return;

        _filtersInUrl = filtersInUrl;
        _search = SearchInUrl;
        _statusFilter = Parse<CollectionStatus>(StatusInUrl);
        _brandFilter = string.IsNullOrWhiteSpace(BrandInUrl) ? null : BrandInUrl;
        _categoryFilter = Parse<ProductCategory>(CategoryInUrl);
        _typeFilter = null;
        _colourFamilyFilter = Guid.TryParse(ColourFamilyInUrl, out var colourFamily) ? colourFamily : null;
        _usageFilter = Parse<UsageFilter>(UsageStatusInUrl);
        _finishFilter = Guid.TryParse(FinishInUrl, out var finish) ? finish : null;
        _labelFilter = Guid.TryParse(LabelInUrl, out var label) ? [label] : [];
    }

    /// <returns>Empty when the text is none of the values: then there is nothing to filter on.</returns>
    private static TEnum? Parse<TEnum>(string? text) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(text, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value : null;

    // ---- Filtering and sorting ----

    private enum ProductSort { Name, Brand, RecentlyBought, RecentlyAdded, Price, UseBy }

    private string? _search;
    private CollectionStatus? _statusFilter;
    private string? _brandFilter;
    private ProductCategory? _categoryFilter;
    private string? _typeFilter;

    /// <summary>The key of the colour family a product must have.</summary>
    private Guid? _colourFamilyFilter;


    /// <summary>The key of the finish a product must have.</summary>
    private Guid? _finishFilter;

    /// <summary>The keys of the labels a product must all have.</summary>
    private IReadOnlyCollection<Guid> _labelFilter = [];

    /// <summary>The usage statuses, by the same names, and the products that have none.</summary>
    private enum UsageFilter { Unopened, InUse, Finished, Decluttered, NotTracked }

    private UsageFilter? _usageFilter;

    private static string UsageFilterLabel(UsageFilter? filter) => filter switch
    {
        UsageFilter.Unopened => UsageStatus.Unopened.ToDisplayName(),
        UsageFilter.InUse => UsageStatus.InUse.ToDisplayName(),
        UsageFilter.Finished => UsageStatus.Finished.ToDisplayName(),
        UsageFilter.Decluttered => UsageStatus.Decluttered.ToDisplayName(),
        UsageFilter.NotTracked => "Not tracked",
        _ => "Any usage status"
    };

    private static bool MatchesUsage(GetMyProductsResponse product, UsageFilter filter) => filter switch
    {
        UsageFilter.Unopened => product.UsageStatus == UsageStatus.Unopened,
        UsageFilter.InUse => product.UsageStatus == UsageStatus.InUse,
        UsageFilter.Finished => product.UsageStatus == UsageStatus.Finished,
        UsageFilter.Decluttered => product.UsageStatus == UsageStatus.Decluttered,
        // Nothing to track about what is still wished for.
        _ => product is { Status: CollectionStatus.Owned, UsageStatus: null }
    };

    /// <summary>The brands of the products in the collection, to filter on.</summary>
    private IEnumerable<string> BrandsInUse =>
        _products.Select(p => p.Brand)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase);

    /// <summary>The types of the products in the collection, to filter on. Not every product has one.</summary>
    private IEnumerable<string> TypesInUse =>
        _products.Select(p => p.Type)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase);

    /// <summary>The colour families of the products in the collection, to filter on.</summary>
    private IReadOnlyList<(Guid Key, string Name)> ColourFamiliesInUse =>
        _products.Select(p => p.ColourFamily)
            .OfType<GetMyProductsResponse.ColourFamilyResponse>()
            .Select(family => (family.Key, family.Name))
            .Distinct()
            .OrderBy(family => family.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    private string ColourFamilyFilterLabel(Guid? key) =>
        ColourFamiliesInUse.FirstOrDefault(family => family.Key == key).Name ?? "All colour families";

    /// <summary>The labels of the products in the collection, to filter on.</summary>
    private IReadOnlyList<(Guid Key, string Name)> LabelsInUse =>
        _products.SelectMany(p => p.Labels)
            .Select(label => (label.Key, label.Name))
            .Distinct()
            .OrderBy(label => label.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>The finishes of the products in the collection, to filter on.</summary>
    private IReadOnlyList<(Guid Key, string Name)> FinishesInUse =>
        _products.Select(p => p.Finish)
            .OfType<GetMyProductsResponse.FinishResponse>()
            .Select(finish => (finish.Key, finish.Name))
            .Distinct()
            .OrderBy(finish => finish.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    private string FinishFilterLabel(Guid? key) => FinishesInUse.FirstOrDefault(finish => finish.Key == key).Name ?? "All finishes";

    private ProductSort _sort = ProductSort.Name;
    private bool _groupByCategory;

    private static string SortLabel(ProductSort sort) => sort switch
    {
        ProductSort.Brand => "Brand",
        ProductSort.RecentlyBought => "Recently bought",
        ProductSort.RecentlyAdded => "Recently added",
        ProductSort.Price => "Price",
        ProductSort.UseBy => "Use by",
        _ => "Name"
    };

    /// <summary>What is chosen in each of the filters, apart from the status, or null in those that are off.</summary>
    private object?[] FilterValues =>
    [
        _brandFilter, _categoryFilter, _typeFilter, _colourFamilyFilter, _usageFilter, _finishFilter,
        _labelFilter.Count > 0 ? string.Join(',', _labelFilter) : null
    ];

    private void ClearFilters()
    {
        _search = null;
        _statusFilter = null;
        _brandFilter = null;
        _categoryFilter = null;
        _typeFilter = null;
        _colourFamilyFilter = null;
        _usageFilter = null;
        _finishFilter = null;
        _labelFilter = [];
    }

    private IEnumerable<GetMyProductsResponse> VisibleProducts
    {
        get
        {
            var products = _products.Where(MatchesSearch);
            if (_statusFilter is { } status)
                products = products.Where(p => p.Status == status);
            if (_brandFilter is { } brand)
                products = products.Where(p => string.Equals(p.Brand, brand, StringComparison.OrdinalIgnoreCase));
            if (_categoryFilter is { } category)
                products = products.Where(p => p.Category == category);
            if (_typeFilter is { } type)
                products = products.Where(p => string.Equals(p.Type, type, StringComparison.OrdinalIgnoreCase));
            if (_colourFamilyFilter is { } colourFamily)
                products = products.Where(p => p.ColourFamily?.Key == colourFamily);
            if (_usageFilter is { } usage)
                products = products.Where(p => MatchesUsage(p, usage));
            if (_finishFilter is { } finish)
                products = products.Where(p => p.Finish?.Key == finish);
            if (_labelFilter.Count > 0)
                products = products.Where(p => _labelFilter.All(key => p.Labels.Any(label => label.Key == key)));

            var byName = products.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(p => p.Shade, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p.Brand);

            // Sorting keeps the order by name within equal ones.
            return _sort switch
            {
                ProductSort.Brand => byName.OrderBy(p => p.Brand, StringComparer.CurrentCultureIgnoreCase),
                ProductSort.RecentlyBought => byName.OrderByDescending(p => p.PurchaseDate ?? DateOnly.MinValue),
                // The ones without a date come last; the list tells in which order those were added.
                ProductSort.RecentlyAdded => products.Reverse().OrderByDescending(p => p.AddedAt),
                ProductSort.Price => byName.OrderByDescending(p => p.PurchasePrice ?? -1),
                // The ones without a date, or for which it doesn't matter any more, come last.
                ProductSort.UseBy => byName.OrderBy(p => p.RelevantUseBy() ?? DateOnly.MaxValue),
                _ => byName
            };
        }
    }

    private bool MatchesSearch(GetMyProductsResponse product) =>
        SearchText.ContainsWords(
            [
                product.Name, product.Brand, product.Shade, product.Type, product.Line, product.ColourFamily?.Name, product.Edition, product.Barcode, product.Notes,
                product.Finish?.Name,
                .. product.Labels.Select(label => label.Name)
            ],
            _search);

    private void OnUserChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });

    public void Dispose() => CurrentUser.Changed -= OnUserChanged;
}
