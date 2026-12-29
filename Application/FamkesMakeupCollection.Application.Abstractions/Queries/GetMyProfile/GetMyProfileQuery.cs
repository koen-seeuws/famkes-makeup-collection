namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProfile;

/// <summary>What the signed-in user can change about their account.</summary>
public record GetMyProfileQuery : IQuery<GetMyProfileQueryReply>;

public record GetMyProfileQueryReply
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }

    /// <summary>The email address they sign in with.</summary>
    public required string Email { get; init; }

    /// <summary>The email address they want instead, as long as they can still confirm it.</summary>
    public string? UnconfirmedEmail { get; init; }

    /// <summary>Whether they can choose another email address: not without emails, as they have to confirm it.</summary>
    public required bool CanChangeEmail { get; init; }

    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public required bool CapitaliseNames { get; init; }
}
