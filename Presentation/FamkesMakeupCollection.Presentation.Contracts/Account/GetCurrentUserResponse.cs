using System.Text.Json.Serialization;

namespace FamkesMakeupCollection.Presentation.Contracts.Account;

/// <summary>The signed-in account.</summary>
public record GetCurrentUserResponse
{
    public required string UserId { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }


    /// <summary>First and last name, or the email address for an account without a name.</summary>
    [JsonIgnore]
    public string DisplayName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}
