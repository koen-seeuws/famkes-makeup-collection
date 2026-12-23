using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

/// <summary>The labels the user can mark the products in their own collection with.</summary>
public partial class Labels
{
    [Inject] private LabelsApiService LabelsApi { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Labels> Logger { get; set; } = default!;

    private LabelFormModel _form = new();

    /// <summary>Empty until they are loaded.</summary>
    private IReadOnlyList<GetMyLabelsResponse>? _labels;

    private bool _busy;

    /// <summary>Whether the labels could not be loaded, so it is not known whether there are any.</summary>
    private bool _failed;

    /// <summary>Common labels the user doesn't have yet.</summary>
    private IReadOnlyList<string> Suggestions => _labels is null
        ? []
        : KnownLabels.All.Except(_labels.Select(label => label.Name), StringComparer.OrdinalIgnoreCase).ToList();

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _failed = false;
        try
        {
            _labels = await LabelsApi.GetMyLabelsAsync();
        }
        catch (Exception ex)
        {
            _failed = true;
            Logger.LogError(ex, "Could not load the labels.");
            Snackbar.Add($"Could not load the labels: {ex.Message}", Severity.Error);
        }
    }

    private async Task AddAsync(string name)
    {
        name = name.Trim();
        var added = await ExecuteAsync(() => LabelsApi.AddLabelAsync(new AddLabelRequest { Name = name }), $"'{name}' added.");

        // What was typed is kept when it failed, to correct it, and when another one was picked.
        if (added && _form.Name.Trim() == name)
            _form = new LabelFormModel();
    }

    private async Task RenameAsync(GetMyLabelsResponse label)
    {
        if (await RenameLabelDialog.ShowAsync(DialogService, label.Name) is { } name)
            await ExecuteAsync(() => LabelsApi.RenameLabelAsync(label.Key, new RenameLabelRequest { Name = name }),
                $"'{label.Name}' is now called '{name}'.");
    }

    private async Task DeleteAsync(GetMyLabelsResponse label)
    {
        var consequence = label.ProductCount > 0
            ? $" It comes off {DisplayNames.Products(label.ProductCount)}; the products themselves stay."
            : null;
        if (await ConfirmDialog.AskAsync(DialogService, "Delete label", $"Are you sure you want to delete '{label.Name}'?{consequence}", "Delete"))
            await ExecuteAsync(() => LabelsApi.DeleteLabelAsync(label.Key), $"'{label.Name}' deleted.");
    }

    /// <returns>Whether it worked. The labels are loaded again either way.</returns>
    private async Task<bool> ExecuteAsync(Func<Task> call, string successMessage)
    {
        if (_busy)
            return false;

        var succeeded = false;
        _busy = true;
        try
        {
            await call();
            succeeded = true;
            Snackbar.Add(successMessage, Severity.Success);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change the labels.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        await LoadAsync();
        _busy = false;
        return succeeded;
    }
}
