using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;

namespace FamkesMakeupCollection.Application.Business.Dispatching;

/// <summary>
/// Runs every command/query in its own DI scope, giving each invocation a fresh unit of work.
/// </summary>
/// <remarks>
/// A Blazor Server circuit's scope lives as long as the browser tab, so services resolved from it (like the
/// <c>DbContext</c>) would otherwise be long-lived and shared by concurrent UI events. In the Web API the extra
/// scope is harmless. Each host's <see cref="IUserContext"/> finds the current user on its own, so nothing
/// needs to be copied into the new scope.
/// </remarks>
internal sealed class UseCaseDispatcher : IUseCaseDispatcher
{
    /// <summary>Taking longer than this is worth a warning, also when it succeeds.</summary>
    private static readonly TimeSpan SlowAfter = TimeSpan.FromSeconds(3);

    // One strongly typed invoker per concrete command/query type, so reflection is only paid once.
    private static readonly ConcurrentDictionary<Type, object> CommandInvokers = new();
    private static readonly ConcurrentDictionary<Type, object> CommandWithReplyInvokers = new();
    private static readonly ConcurrentDictionary<Type, object> QueryInvokers = new();

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<UseCaseDispatcher> _logger;

    public UseCaseDispatcher(IServiceScopeFactory scopeFactory, ILogger<UseCaseDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task SendAsync(ICommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var invoker = (CommandInvoker)CommandInvokers.GetOrAdd(command.GetType(),
            static type => Activator.CreateInstance(typeof(CommandInvoker<>).MakeGenericType(type))!);

        await using var scope = _scopeFactory.CreateAsyncScope();
        await LogDurationAsync(command, async () =>
        {
            await invoker.HandleAsync(command, scope.ServiceProvider, cancellationToken);
            return true;
        });
    }

    public async Task<TReply> SendAsync<TReply>(ICommandInterfaces<TReply> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var invoker = (CommandWithReplyInvoker<TReply>)CommandWithReplyInvokers.GetOrAdd(command.GetType(),
            static type => Activator.CreateInstance(
                typeof(CommandWithReplyInvoker<,>).MakeGenericType(type, typeof(TReply)))!);

        await using var scope = _scopeFactory.CreateAsyncScope();
        return await LogDurationAsync(command, () => invoker.HandleAsync(command, scope.ServiceProvider, cancellationToken));
    }

    public async Task<TReply> QueryAsync<TReply>(IQuery<TReply> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var invoker = (QueryInvoker<TReply>)QueryInvokers.GetOrAdd(query.GetType(),
            static type => Activator.CreateInstance(
                typeof(QueryInvoker<,>).MakeGenericType(type, typeof(TReply)))!);

        await using var scope = _scopeFactory.CreateAsyncScope();
        return await LogDurationAsync(query, () => invoker.HandleAsync(query, scope.ServiceProvider, cancellationToken));
    }

    /// <summary>
    /// Logs how long a command or query took. Only its name is logged, never its contents: those can be a password or
    /// an invite token.
    /// </summary>
    private async Task<T> LogDurationAsync<T>(object useCase, Func<Task<T>> handle)
    {
        var name = useCase.GetType().Name;
        var start = Stopwatch.GetTimestamp();

        T result;
        try
        {
            result = await handle();
        }
        catch (Exception exception)
        {
            // Whoever called decides how bad this is, and logs the exception itself.
            _logger.LogDebug("{UseCase} failed after {ElapsedMs:0} ms: {ExceptionType}.",
                name, Stopwatch.GetElapsedTime(start).TotalMilliseconds, exception.GetType().Name);
            throw;
        }

        var elapsed = Stopwatch.GetElapsedTime(start);
        if (elapsed > SlowAfter)
            _logger.LogWarning("{UseCase} was slow: it took {ElapsedMs:0} ms.", name, elapsed.TotalMilliseconds);
        else
            _logger.LogDebug("{UseCase} took {ElapsedMs:0} ms.", name, elapsed.TotalMilliseconds);

        return result;
    }

    private abstract class CommandInvoker
    {
        public abstract Task HandleAsync(ICommand command, IServiceProvider services, CancellationToken ct);
    }

    private sealed class CommandInvoker<TCommand> : CommandInvoker where TCommand : ICommand
    {
        public override Task HandleAsync(ICommand command, IServiceProvider services, CancellationToken ct) =>
            services.GetRequiredService<ICommandHandler<TCommand>>().HandleAsync((TCommand)command, ct);
    }

    private abstract class CommandWithReplyInvoker<TReply>
    {
        public abstract Task<TReply> HandleAsync(ICommandInterfaces<TReply> command, IServiceProvider services, CancellationToken ct);
    }

    private sealed class CommandWithReplyInvoker<TCommand, TReply> : CommandWithReplyInvoker<TReply>
        where TCommand : ICommandInterfaces<TReply>
    {
        public override Task<TReply> HandleAsync(ICommandInterfaces<TReply> command, IServiceProvider services, CancellationToken ct) =>
            services.GetRequiredService<ICommandHandler<TCommand, TReply>>().HandleAsync((TCommand)command, ct);
    }

    private abstract class QueryInvoker<TReply>
    {
        public abstract Task<TReply> HandleAsync(IQuery<TReply> query, IServiceProvider services, CancellationToken ct);
    }

    private sealed class QueryInvoker<TQuery, TReply> : QueryInvoker<TReply>
        where TQuery : IQuery<TReply>
    {
        public override Task<TReply> HandleAsync(IQuery<TReply> query, IServiceProvider services, CancellationToken ct) =>
            services.GetRequiredService<IQueryHandler<TQuery, TReply>>().HandleAsync((TQuery)query, ct);
    }
}
