namespace FamkesMakeupCollection.Presentation.Contracts.Account;

/// <summary>What the signed-in user can change about their account.</summary>
public record GetMyProfileResponse
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }

    /// <summary>The email address they sign in with.</summary>
    public required string Email { get; init; }

    /// <summary>The email address they want instead, as long as they can still confirm it.</summary>
    public string? UnconfirmedEmail { get; init; }

    /// <summary>Whether they can choose another email address: not when the app can't send emails.</summary>
    public required bool CanChangeEmail { get; init; }

    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public required bool CapitaliseNames { get; init; }
}
