namespace FamkesMakeupCollection.Presentation.Contracts.Account;

public record ChangePasswordRequest
{
    public required string CurrentPassword { get; init; }
    public required string NewPassword { get; init; }
}
