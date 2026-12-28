using Microsoft.AspNetCore.Components;
using MudBlazor;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Components.Pages;

/// <summary>Where the user changes their own name, email address, password and preferences.</summary>
public partial class Profile
{
    [Inject] private AccountApiService AccountApi { get; set; } = default!;
    [Inject] private CurrentUser CurrentUser { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Profile> Logger { get; set; } = default!;

    /// <summary>Empty until it is loaded.</summary>
    private GetMyProfileResponse? _profile;

    private NameFormModel _nameForm = new();
    private EmailFormModel _emailForm = new();
    private PasswordFormModel _passwordForm = new();
    private bool _capitaliseNames;
    private bool _busy;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _profile = await AccountApi.GetMyProfileAsync();
            _nameForm = new NameFormModel { FirstName = _profile.FirstName, LastName = _profile.LastName };
            _capitaliseNames = _profile.CapitaliseNames;
            CurrentUser.SetPreferences(_capitaliseNames);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not load the profile.");
            Snackbar.Add($"Could not load your profile: {ex.Message}", Severity.Error);
        }
    }

    private Task ChangeNameAsync() => ExecuteAsync(async () =>
    {
        await AccountApi.ChangeNameAsync(new ChangeNameRequest { FirstName = _nameForm.FirstName, LastName = _nameForm.LastName });
        Snackbar.Add("Your name is changed.", Severity.Success);

        // Also shows it at the top of the page.
        CurrentUser.Set(await AccountApi.GetCurrentUserAsync());
    });

    private Task ChangeEmailAsync() => ExecuteAsync(async () =>
    {
        var email = _emailForm.Email.Trim();
        await AccountApi.ChangeEmailAsync(new ChangeEmailRequest { Email = email, Password = _emailForm.Password });
        Snackbar.Add($"We emailed a link to {email}.", Severity.Success);

        _emailForm = new EmailFormModel();
        _profile = await AccountApi.GetMyProfileAsync();
    });

    private Task ChangePasswordAsync() => ExecuteAsync(async () =>
    {
        await AccountApi.ChangePasswordAsync(new ChangePasswordRequest
        {
            CurrentPassword = _passwordForm.CurrentPassword,
            NewPassword = _passwordForm.NewPassword
        });
        Snackbar.Add("Your password is changed.", Severity.Success);

        _passwordForm = new PasswordFormModel();
    });

    private async Task ChangePreferencesAsync()
    {
        await ExecuteAsync(async () =>
        {
            await AccountApi.ChangePreferencesAsync(new ChangePreferencesRequest { CapitaliseNames = _capitaliseNames });
            Snackbar.Add("Your preferences are saved.", Severity.Success);

            // The forms look at it there.
            CurrentUser.SetPreferences(_capitaliseNames);
        });

        // Goes back when it is not saved.
        _capitaliseNames = CurrentUser.CapitaliseNames;
    }

    /// <summary>Says why it failed, if it did. The form keeps what was filled in then, to correct it.</summary>
    private async Task ExecuteAsync(Func<Task> change)
    {
        _busy = true;
        try
        {
            await change();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            Snackbar.Add(ex.Message, Severity.Warning);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not change the profile.");
            Snackbar.Add($"Something went wrong: {ex.Message}", Severity.Error);
        }
        finally
        {
            _busy = false;
        }
    }
}
