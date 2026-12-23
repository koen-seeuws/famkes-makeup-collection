namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

public record AccountDto(string UserId, string FirstName, string LastName, string Email)
{
    /// <summary>First and last name, or the email address for an account without a name.</summary>
    public string DisplayName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}
