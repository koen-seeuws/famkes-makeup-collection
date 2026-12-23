namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>The created account's id, or why no account was created (e.g. the email is already taken).</summary>
public record RedeemInviteResultDto(string? UserId, IReadOnlyList<string> Errors)
{
    public bool Succeeded => UserId is not null;

    public static RedeemInviteResultDto Success(string userId) => new(userId, []);
    public static RedeemInviteResultDto Failure(params string[] errors) => new(null, errors);
}
