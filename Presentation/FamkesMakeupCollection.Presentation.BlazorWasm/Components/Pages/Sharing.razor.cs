using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Components.Dialogs;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

/// <summary>Who the user shares their own collection with, and the collections that are shared with them.</summary>
public partial class Sharing
{
    /// <summary>What somebody else can be allowed to do.</summary>
    private static readonly CollectionRole[] Roles = [CollectionRole.Viewer, CollectionRole.Editor];

    [Inject] private CollectionApiService CollectionApi { get; set; } = default!;
    [Inject] private OpenCollection Collection { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Sharing> Logger { get; set; } = default!;

    private ShareFormModel _form = new();

    /// <summary>Empty until they are loaded.</summary>
    private IReadOnlyList<GetCollectionMembersResponse>? _members;

    private bool _busy;

    private IReadOnlyList<GetMyCollectionsResponse> SharedWithMe =>
        Collection.All.Where(c => c.Role != CollectionRole.Owner).ToList();

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            _members = await CollectionApi.GetCollectionMembersAsync();
            // Also updates the list of collections in the menu.
            Collection.SetAll(await CollectionApi.GetMyCollectionsAsync());
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not load who shares with whom.");
            Snackbar.Add($"Could not load who shares with whom: {ex.Message}", Severity.Error);
        }
    }

    private async Task ShareAsync()
    {
        var email = _form.Email.Trim();
        var shared = await ExecuteAsync(
            () => CollectionApi.ShareCollectionAsync(new ShareCollectionRequest { Email = email, Role = _form.Role }),
            $"Your collection is shared with {email}.");

        // Kept when it failed, to correct it.
        if (shared)
            _form = new ShareFormModel { Role = _form.Role };
    }

    private Task ChangeRoleAsync(GetCollectionMembersResponse member, CollectionRole role) => role == member.Role
        ? Task.CompletedTask
        : ExecuteAsync(() => CollectionApi.ChangeMemberRoleAsync(member.UserId, new ChangeMemberRoleRequest { Role = role }),
            role == CollectionRole.Editor
                ? $"{NameOf(member)} can change your collection now."
                : $"{NameOf(member)} can only look at your collection now.");

    private async Task StopSharingAsync(GetCollectionMembersResponse member)
    {
        if (await ConfirmDialog.AskAsync(DialogService, "Stop sharing",
                $"Stop sharing your collection with {NameOf(member)}? They won't see it any more.", "Stop sharing"))
            await ExecuteAsync(() => CollectionApi.StopSharingCollectionAsync(member.UserId),
                $"Your collection is no longer shared with {NameOf(member)}.");
    }

    private async Task LeaveAsync(GetMyCollectionsResponse collection)
    {
        if (await ConfirmDialog.AskAsync(DialogService, "Leave collection",
                $"Leave the collection of {collection.OwnerName}? You won't see it any more, unless they share it with you again.", "Leave"))
            await ExecuteAsync(() => CollectionApi.LeaveCollectionAsync(collection.Key),
                $"You left the collection of {collection.OwnerName}.");
    }

    /// <returns>Whether it worked. The lists are loaded again either way.</returns>
    private async Task<bool> ExecuteAsync(Func<Task> call, string successMessage)
    {
        var succeeded = false;
        _busy = true;
        try
        {
            await call();
            succeeded = true;
            Snackbar.Add(successMessage, Severity.Success);
        }
        catch (KeyNotFoundException)
        {
            Snackbar.Add("That collection is no longer shared.", Severity.Warning);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change who shares with whom.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }

        await LoadAsync();
        _busy = false;
        return succeeded;
    }

    private static string NameOf(GetCollectionMembersResponse member) => member.Name ?? "Somebody without an account";
}
