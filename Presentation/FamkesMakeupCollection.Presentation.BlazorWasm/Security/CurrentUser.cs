using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Security;

/// <summary>
/// The signed-in user, set by <see cref="ApiAuthenticationStateProvider"/> when the app starts, and by the profile page when
/// their name or preferences change.
/// </summary>
public sealed class CurrentUser
{
    /// <summary>The account id, which owns the user's makeup collection.</summary>
    public string? UserId { get; private set; }

    /// <summary>First and last name, or the email address for an account without a name.</summary>
    public string? DisplayName { get; private set; }

    public bool IsSignedIn => UserId is not null;

    public bool IsAdmin { get; private set; }

    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public bool CapitaliseNames { get; private set; }

    /// <summary>Raised when the user signs in or out, or changes their name or preferences.</summary>
    public event Action? Changed;

    internal void Set(GetCurrentUserResponse? user)
    {
        if (user?.UserId == UserId && user?.DisplayName == DisplayName && (user?.IsAdmin ?? false) == IsAdmin
            && (user?.CapitaliseNames ?? false) == CapitaliseNames)
            return;

        UserId = user?.UserId;
        DisplayName = user?.DisplayName;
        IsAdmin = user?.IsAdmin ?? false;
        CapitaliseNames = user?.CapitaliseNames ?? false;
        Changed?.Invoke();
    }

    /// <summary>Their preferences as they are stored now: they may have changed them on another device.</summary>
    internal void SetPreferences(bool capitaliseNames)
    {
        if (capitaliseNames == CapitaliseNames)
            return;

        CapitaliseNames = capitaliseNames;
        Changed?.Invoke();
    }

    /// <summary>The name of an item that is filled in, the way the user wants to see it.</summary>
    public string WriteItemName(string name) => CapitaliseNames ? ItemName.Capitalise(name) : name;
}
