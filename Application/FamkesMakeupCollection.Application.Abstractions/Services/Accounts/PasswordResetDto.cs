namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <param name="Account">The account whose password can be changed.</param>
/// <param name="Token">The secret for the link; it is not stored and cannot be retrieved later.</param>
public record PasswordResetDto(AccountDto Account, string Token);
