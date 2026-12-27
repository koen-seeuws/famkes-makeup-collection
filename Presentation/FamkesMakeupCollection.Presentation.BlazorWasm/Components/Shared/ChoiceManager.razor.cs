using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Shared;

public partial class ChoiceManager
{
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<ChoiceManager> Logger { get; set; } = default!;

    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    /// <summary>What one of them is called, e.g. "label".</summary>
    [Parameter, EditorRequired] public string Kind { get; set; } = string.Empty;

    /// <summary>What several of them are called, e.g. "labels".</summary>
    [Parameter, EditorRequired] public string Kinds { get; set; } = string.Empty;

    /// <summary>What they are for.</summary>
    [Parameter, EditorRequired] public string Purpose { get; set; } = string.Empty;

    /// <summary>Shown below the field for the name of a new one.</summary>
    [Parameter] public string? Example { get; set; }

    /// <summary>The name of the filter in the address of the page with the products.</summary>
    [Parameter, EditorRequired] public string FilterName { get; set; } = string.Empty;

    /// <summary>Common ones, which take one click to add.</summary>
    [Parameter] public IReadOnlyList<string> Suggestions { get; set; } = [];

    /// <summary>Loads the ones in the user's own collection, by name.</summary>
    [Parameter, EditorRequired] public Func<Task<IReadOnlyList<Choice>>> Load { get; set; } = default!;

    [Parameter, EditorRequired] public Func<string, Task> Add { get; set; } = default!;
    [Parameter, EditorRequired] public Func<Guid, string, Task> Rename { get; set; } = default!;
    [Parameter, EditorRequired] public Func<Guid, Task> Delete { get; set; } = default!;

    private ChoiceFormModel _form = new();

    /// <summary>Empty until they are loaded.</summary>
    private IReadOnlyList<Choice>? _choices;

    private bool _busy;

    /// <summary>Whether they could not be loaded, so it is not known whether there are any.</summary>
    private bool _failed;

    /// <summary>Common ones the user doesn't have yet.</summary>
    private IReadOnlyList<string> MissingSuggestions => _choices is null
        ? []
        : Suggestions.Except(_choices.Select(choice => choice.Name), StringComparer.OrdinalIgnoreCase).ToList();

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _failed = false;
        try
        {
            _choices = await Load();
        }
        catch (Exception ex)
        {
            _failed = true;
            Logger.LogError(ex, "Could not load the {Kinds}.", Kinds);
            Snackbar.Add($"Could not load the {Kinds}: {ex.Message}", Severity.Error);
        }
    }

    private async Task AddAsync(string name)
    {
        name = name.Trim();
        var added = await ExecuteAsync(() => Add(name), $"'{name}' added.");

        // What was typed is kept when it failed, to correct it, and when another one was picked.
        if (added && _form.Name.Trim() == name)
            _form = new ChoiceFormModel();
    }

    private async Task RenameAsync(Choice choice)
    {
        if (await RenameDialog.ShowAsync(DialogService, Kind, choice.Name) is { } name)
            await ExecuteAsync(() => Rename(choice.Key, name), $"'{choice.Name}' is now called '{name}'.");
    }

    private async Task DeleteAsync(Choice choice)
    {
        var consequence = choice.ProductCount > 0
            ? $" It comes off {DisplayNames.Products(choice.ProductCount)}; the products themselves stay."
            : null;
        if (await ConfirmDialog.AskAsync(DialogService, $"Delete {Kind}", $"Are you sure you want to delete '{choice.Name}'?{consequence}", "Delete"))
            await ExecuteAsync(() => Delete(choice.Key), $"'{choice.Name}' deleted.");
    }

    /// <returns>Whether it worked. They are loaded again either way.</returns>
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
            Logger.LogError(ex, "Could not change the {Kinds}.", Kinds);
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        await LoadAsync();
        _busy = false;
        return succeeded;
    }

    /// <summary>What it is called in the page, e.g. "holy-grail" for "holy grail".</summary>
    private static string Slug(string text) => text.Replace(' ', '-');
}
