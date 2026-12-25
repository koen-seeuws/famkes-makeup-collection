namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailUndo;

/// <summary>The email address behind a link to put it back, if the link still works. Needs no signed-in user.</summary>
public record GetOpenEmailUndoQuery : IQuery<GetOpenEmailUndoQueryReply?>
{
    public required string Token { get; init; }
}

/// <summary>A link that can still be used.</summary>
public record GetOpenEmailUndoQueryReply
{
    /// <summary>The email address the account gets back.</summary>
    public required string Email { get; init; }
}
