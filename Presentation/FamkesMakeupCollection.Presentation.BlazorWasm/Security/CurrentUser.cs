namespace FamkesMakeupCollection.Presentation.BlazorWasm.Security;

/// <summary>
/// The signed-in user, set by <see cref="ApiAuthenticationStateProvider"/> when the app starts, and by the profile page when
/// their name changes.
/// </summary>
public sealed class CurrentUser
{
    /// <summary>The account id, which owns the user's makeup collection.</summary>
    public string? UserId { get; private set; }

    /// <summary>First and last name, or the email address for an account without a name.</summary>
    public string? DisplayName { get; private set; }

    public bool IsSignedIn => UserId is not null;

    public bool IsAdmin { get; private set; }

    /// <summary>Raised when the user signs in or out, or changes their name.</summary>
    public event Action? Changed;

    internal void Set(GetCurrentUserResponse? user)
    {
        if (user?.UserId == UserId && user?.DisplayName == DisplayName && (user?.IsAdmin ?? false) == IsAdmin)
            return;

        UserId = user?.UserId;
        DisplayName = user?.DisplayName;
        IsAdmin = user?.IsAdmin ?? false;
        Changed?.Invoke();
    }
}
