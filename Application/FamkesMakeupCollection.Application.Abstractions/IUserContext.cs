namespace FamkesMakeupCollection.Application.Abstractions;

/// <summary>Provides the identity of the user on whose behalf the current request is executed.</summary>
public interface IUserContext
{
    /// <summary>The id of the current user's account, used as the owner of their makeup collection.</summary>
    string UserId { get; }

    /// <summary>Whether the current user is an administrator, who can invite people and see all accounts.</summary>
    bool IsAdmin { get; }
}

public static class UserContextExtensions
{
    /// <exception cref="UnauthorizedAccessException">The current user is not an administrator.</exception>
    public static void EnsureAdmin(this IUserContext userContext)
    {
        if (!userContext.IsAdmin)
            throw new UnauthorizedAccessException("Only administrators can manage accounts and invites.");
    }
}
