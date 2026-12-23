using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;

/// <summary>A form in a dialog, which stays open with everything in it until it is saved.</summary>
public abstract class FormDialogBase : ComponentBase
{
    [CascadingParameter] protected IMudDialogInstance MudDialog { get; set; } = default!;

    [Inject] protected FormSavingService FormSaving { get; set; } = default!;

    /// <summary>Raised when the page behind should reload: the form was saved, or what it is about no longer exists.</summary>
    [Parameter] public EventCallback OnSaved { get; set; }

    /// <summary>Opens an existing item read-only; its form only shows after pressing Edit.</summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>Whether the form shows, rather than the read-only details.</summary>
    protected bool IsEditing { get; private set; }

    /// <summary>Whether the form is being saved right now: until then it can't be changed or closed.</summary>
    protected bool IsSaving { get; private set; }

    /// <summary>The element around the form.</summary>
    protected ElementReference FormArea { get; set; }

    private bool _focusForm;

    /// <summary>How to open the dialog. Only the details also close by clicking next to them or pressing Escape: a form would be lost.</summary>
    public static DialogOptions OptionsFor(ItemPicturesModel pictures) => new()
    {
        MaxWidth = MaxWidth.Medium, FullWidth = true, BackdropClick = !pictures.IsNew, CloseOnEscapeKey = !pictures.IsNew
    };

    protected override void OnInitialized() => IsEditing = !ReadOnly;

    /// <summary>Shows the form in place of the details.</summary>
    protected async Task EditAsync()
    {
        IsEditing = true;
        _focusForm = true;
        await MudDialog.SetOptionsAsync(MudDialog.Options with { BackdropClick = false, CloseOnEscapeKey = false });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The Edit button had the focus, and is gone now.
        if (_focusForm && FormArea.Context is not null)
        {
            _focusForm = false;
            await FormArea.FocusAsync();
        }
    }

    protected async Task SaveAsync(Func<Task<SaveResult>> save)
    {
        if (IsSaving)
            return;

        IsSaving = true;
        SaveResult result;
        try
        {
            result = await save();
        }
        finally
        {
            IsSaving = false;
        }

        if (result == SaveResult.Saved)
            MudDialog.Close();
        if (result != SaveResult.Failed)
            await OnSaved.InvokeAsync();
    }
}
