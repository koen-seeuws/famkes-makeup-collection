using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Shared;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

/// <summary>A page with items on cards. An item that was added or edited comes into view, as its card may be anywhere on the page.</summary>
public abstract class ItemsPageBase : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>The item that was just added or edited, until its card is in view.</summary>
    private Guid? _savedItem;

    /// <summary>Loads everything the page shows.</summary>
    protected abstract Task LoadAsync();

    /// <summary>Loads everything again after a form was saved.</summary>
    /// <param name="savedItem">The item the form was about, also when it is new.</param>
    protected async Task ReloadAfterSavingAsync(Guid? savedItem)
    {
        await LoadAsync();
        _savedItem = savedItem;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_savedItem is not { } item)
            return;

        _savedItem = null;

        // Nothing happens when there is no card: the item doesn't match the filters any more, or was moved off the wishlist.
        await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./" + Assets["Components/Shared/ItemCard.razor.js"]);
        await module.InvokeVoidAsync("showInTheMiddle", ItemCard.ElementId(item));
    }
}
