namespace FamkesMakeupCollection.Application.Abstractions.Commands.CreateFirstAdminInvite;

/// <summary>
/// While nobody is an administrator, replaces any earlier administrator invite with a new one and replies with its
/// token (otherwise <c>null</c>), so whoever runs the server can create the first account. Run at startup.
/// </summary>
public record CreateFirstAdminInviteCommand : ICommandInterfaces<CreateFirstAdminInviteCommandReply?>
{
    public required TimeSpan ValidFor { get; init; }
}

/// <summary>The new administrator invite.</summary>
public record CreateFirstAdminInviteCommandReply
{
    /// <summary>The secret for the invite link; it is not stored and cannot be retrieved later.</summary>
    public required string Token { get; init; }
}
