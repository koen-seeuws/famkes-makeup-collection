using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Shared;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

/// <summary>A page with items on cards. An item that was edited comes back into view, as its card may be elsewhere now.</summary>
public abstract class ItemsPageBase : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>The item that was just edited, until its card is in view.</summary>
    private Guid? _editedItem;

    /// <summary>Loads everything the page shows.</summary>
    protected abstract Task LoadAsync();

    /// <summary>Loads everything again after a form was saved.</summary>
    /// <param name="editedItem">Empty when the form was about a new item: the page stays where it is then.</param>
    protected async Task ReloadAfterSavingAsync(Guid? editedItem)
    {
        await LoadAsync();
        _editedItem = editedItem;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_editedItem is not { } item)
            return;

        _editedItem = null;

        // Nothing happens when there is no card: the item doesn't match the filters any more, or was moved off the wishlist.
        await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./" + Assets["Components/Shared/ItemCard.razor.js"]);
        await module.InvokeVoidAsync("showInTheMiddle", ItemCard.ElementId(item));
    }
}
