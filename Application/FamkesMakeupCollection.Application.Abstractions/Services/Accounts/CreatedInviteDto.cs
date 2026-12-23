namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <param name="Token">The secret for the invite link; it is not stored and cannot be retrieved later.</param>
public record CreatedInviteDto(string Token, DateTime ExpiresAt);
