using FamkesMakeupCollection.Application.Abstractions;

namespace FamkesMakeupCollection.Tests.UnitTests;

internal static class UseCaseDispatcherExtensions
{
    /// <summary>Executes a command of which it isn't known here whether it has a reply, and leaves out that reply.</summary>
    public static Task SendAnyAsync(this IUseCaseDispatcher dispatcher, ICommand command, CancellationToken cancellationToken = default) =>
        dispatcher.SendAsync((dynamic)command, cancellationToken);
}
