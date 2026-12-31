using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>
/// Saves the form of a product or tool, and tells the user how that went. It never throws, so the form can stay open for
/// another try.
/// </summary>
public sealed class FormSavingService
{
    private readonly ProductsApiService _productsApi;
    private readonly ToolsApiService _toolsApi;
    private readonly ISnackbar _snackbar;
    private readonly ILogger<FormSavingService> _logger;

    /// <summary>What went wrong the last time, as long as it is shown.</summary>
    private Snackbar? _problem;

    public FormSavingService(ProductsApiService productsApi, ToolsApiService toolsApi, ISnackbar snackbar, ILogger<FormSavingService> logger)
    {
        _productsApi = productsApi;
        _toolsApi = toolsApi;
        _snackbar = snackbar;
        _logger = logger;
    }

    public Task<SaveResult> SaveAsync(ProductFormModel product, ItemPicturesModel pictures) => SaveAsync(product.Name, pictures,
        () => _productsApi.AddProductAsync(product.ToAddRequest() with { ThumbnailPictureIndex = pictures.AddedThumbnailIndex }, pictures.Added),
        key => _productsApi.UpdateProductAsync(key, product.ToUpdateRequest() with { Pictures = pictures.ToRequest() }, pictures.Added));

    public Task<SaveResult> SaveAsync(ToolFormModel tool, ItemPicturesModel pictures) => SaveAsync(tool.Name, pictures,
        () => _toolsApi.AddToolAsync(tool.ToAddRequest() with { ThumbnailPictureIndex = pictures.AddedThumbnailIndex }, pictures.Added),
        key => _toolsApi.UpdateToolAsync(key, tool.ToUpdateRequest() with { Pictures = pictures.ToRequest() }, pictures.Added));

    /// <summary>
    /// Saves an item together with its new pictures and what was changed about the others: all of it, or nothing. A new
    /// item gets its key.
    /// </summary>
    private async Task<SaveResult> SaveAsync(string name, ItemPicturesModel pictures, Func<Task<AddItemResponse>> add, Func<Guid, Task> update)
    {
        var done = pictures.IsNew ? "added" : "updated";

        // Pictures chosen right before pressing Save.
        await pictures.Adding;

        if (_problem is not null)
            _snackbar.Remove(_problem);
        _problem = null;

        try
        {
            if (pictures.Added.Sum(p => (long)p.Content.Length) > ItemUpload.MaxPicturesBytes)
                throw new ArgumentException("The new pictures are too large together. Delete some of them, and add those after saving.");

            if (pictures.ItemKey is { } key)
                await update(key);
            else
                pictures.ItemKey = (await add()).Key;
        }
        catch (KeyNotFoundException)
        {
            Report($"'{name}' can't be saved: it no longer exists.");
            return SaveResult.Gone;
        }
        catch (Exception ex)
        {
            // Not for invalid input, which is up to the user.
            if (ex is not ArgumentException)
                _logger.LogError(ex, "A form could not be saved.");

            Report($"'{name}' is not saved: {ex.Message}");
            return SaveResult.Failed;
        }

        _snackbar.Add($"'{name}' {done}.", Severity.Success);
        return SaveResult.Saved;
    }

    private void Report(string problem) => _problem = _snackbar.Add(problem, Severity.Warning);
}
