namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>What became of a new email address that somebody confirmed.</summary>
/// <param name="OldEmail">The email address the account had until now.</param>
/// <param name="Errors">Why the account still has it (e.g. the link has expired).</param>
public record ConfirmEmailChangeResultDto(string? OldEmail, IReadOnlyList<string> Errors)
{
    public static ConfirmEmailChangeResultDto Changed(string oldEmail) => new(oldEmail, []);
    public static ConfirmEmailChangeResultDto Failure(params string[] errors) => new(null, errors);
}
