using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

public partial class Tools : IDisposable
{
    [Inject] private ToolsApiService ToolsApi { get; set; } = default!;
    [Inject] private ProductsApiService ProductsApi { get; set; } = default!;
    [Inject] private CurrentUser CurrentUser { get; set; } = default!;
    [Inject] private OpenCollection Collection { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Tools> Logger { get; set; } = default!;

    /// <summary>In the order they were added.</summary>
    private IReadOnlyList<GetMyToolsResponse> _tools = [];

    /// <summary>The brands of the tools and products, suggested first when entering a tool.</summary>
    private IReadOnlyList<string> _brands = [];

    private bool _loading;

    /// <summary>Whether the tools could not be loaded, so it is not known whether there are any.</summary>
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
            _tools = [];
            _brands = [];
            return;
        }

        _loading = true;
        _failed = false;
        try
        {
            _tools = (await ToolsApi.GetMyToolsAsync()).ToList();
            var products = await ProductsApi.GetMyProductsAsync();
            _brands = _tools.Select(t => t.Brand).OfType<string>()
                .Concat(products.Select(p => p.Brand))
                .Distinct(StringComparer.OrdinalIgnoreCase)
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
            Logger.LogError(ex, "Could not load the tools.");
            Snackbar.Add($"Could not load the tools: {ex.Message}", Severity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    private Task AddToolAsync() => ShowToolDialogAsync("Add tool", new ToolFormModel { Status = CollectionStatus.Owned },
        ItemPicturesModel.ForNew(CollectionItemType.Tool));

    private Task OpenToolAsync(GetMyToolsResponse tool) => ShowToolDialogAsync(tool.Name, ToolFormModel.From(tool),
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

    /// <summary>Shows the tool form; an existing tool opens read-only, with its pictures.</summary>
    private Task ShowToolDialogAsync(string title, ToolFormModel model, ItemPicturesModel pictures,
        Func<Task<bool>>? onDelete = null)
    {
        var parameters = new DialogParameters<ToolDialog>
        {
            { d => d.Model, model },
            { d => d.OnDuplicate, EventCallback.Factory.Create<ItemPicturesModel>(this, copies => ShowToolDialogAsync("Duplicate tool", model, copies)) },
            { d => d.ReadOnly, !pictures.IsNew },
            { d => d.OnDelete, onDelete },
            { d => d.Pictures, pictures },
            { d => d.OnSaved, EventCallback.Factory.Create(this, () => ReloadAfterSavingAsync(pictures.ItemKey)) },
            { d => d.Brands, _brands }
        };
        return DialogService.ShowAsync<ToolDialog>(title, parameters, FormDialogBase.OptionsFor(pictures));
    }

    /// <returns>Whether it worked, or the tool no longer exists. Otherwise it can be tried again.</returns>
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
            Snackbar.Add("That tool no longer exists.", Severity.Warning);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change a tool.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        return false;
    }

    // ---- Filtering and sorting ----

    private enum ToolSort { Type, Name, Brand, RecentlyBought, RecentlyAdded }

    private string? _search;
    private CollectionStatus? _statusFilter;
    private ToolType? _typeFilter;
    private string? _brandFilter;
    private ToolSort _sort = ToolSort.Type;

    private static string SortLabel(ToolSort sort) => sort switch
    {
        ToolSort.Name => "Name",
        ToolSort.Brand => "Brand",
        ToolSort.RecentlyBought => "Recently bought",
        ToolSort.RecentlyAdded => "Recently added",
        _ => "Type"
    };

    /// <summary>The brands of the tools in the collection, to filter on.</summary>
    private IEnumerable<string> BrandsInUse =>
        _tools.Select(t => t.Brand)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase);

    /// <summary>What is chosen in each of the filters, apart from the status, or null in those that are off.</summary>
    private object?[] FilterValues => [_typeFilter, _brandFilter];

    private void ClearFilters()
    {
        _search = null;
        _statusFilter = null;
        _typeFilter = null;
        _brandFilter = null;
    }

    private IEnumerable<GetMyToolsResponse> VisibleTools
    {
        get
        {
            var tools = _tools.Where(MatchesSearch);
            if (_statusFilter is { } status)
                tools = tools.Where(t => t.Status == status);
            if (_typeFilter is { } type)
                tools = tools.Where(t => t.Type == type);
            if (_brandFilter is { } brand)
                tools = tools.Where(t => string.Equals(t.Brand, brand, StringComparison.OrdinalIgnoreCase));

            var byName = tools.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase);

            // Sorting keeps the order by name within equal ones.
            return _sort switch
            {
                ToolSort.Name => byName,
                ToolSort.Brand => byName.OrderBy(t => t.Brand is null).ThenBy(t => t.Brand, StringComparer.CurrentCultureIgnoreCase),
                ToolSort.RecentlyBought => byName.OrderByDescending(t => t.PurchaseDate ?? DateOnly.MinValue),
                // The ones without a date come last; the list tells in which order those were added.
                ToolSort.RecentlyAdded => tools.Reverse().OrderByDescending(t => t.AddedAt),
                _ => byName.OrderBy(t => t.Type)
            };
        }
    }

    private bool MatchesSearch(GetMyToolsResponse tool) =>
        SearchText.ContainsWords([tool.Name, tool.Brand, tool.Model, tool.Colour, tool.Notes], _search);

    private void OnUserChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });

    public void Dispose() => CurrentUser.Changed -= OnUserChanged;
}
