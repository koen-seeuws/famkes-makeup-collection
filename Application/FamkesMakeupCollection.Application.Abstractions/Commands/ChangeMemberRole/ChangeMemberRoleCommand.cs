using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Commands.ChangeMemberRole;

/// <summary>Changes what somebody may do with the signed-in user's collection.</summary>
public record ChangeMemberRoleCommand : ICommand
{
    /// <summary>The account id of whom it is shared with.</summary>
    public required string UserId { get; init; }

    public required CollectionRole Role { get; init; }
}
