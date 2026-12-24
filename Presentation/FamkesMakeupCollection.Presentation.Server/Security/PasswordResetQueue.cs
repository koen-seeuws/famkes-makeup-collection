using System.Threading.Channels;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;

namespace FamkesMakeupCollection.Presentation.Server.Security;

/// <summary>
/// Emails the people who forgot their password one by one, after the page has replied to them: sending an email takes a
/// while, so waiting for it would tell who has an account and who doesn't.
/// </summary>
public sealed class PasswordResetQueue : BackgroundService
{
    private readonly Channel<string> _emails = Channel.CreateBounded<string>(100);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PasswordResetQueue> _logger;

    public PasswordResetQueue(IServiceScopeFactory scopeFactory, ILogger<PasswordResetQueue> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Has a link to choose a new password emailed to this address, if somebody has an account with it.</summary>
    public void Add(string email)
    {
        if (!_emails.Writer.TryWrite(email))
            _logger.LogWarning("Somebody asked for a new password, but too many others are still waiting for theirs.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _emails.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IUseCaseDispatcher>()
                    .SendAsync(new SendPasswordResetCommand { Email = email }, stoppingToken);
            }
            catch (EmailUnavailableException ex)
            {
                _logger.LogError(ex, "A link to choose a new password could not be emailed: {Reason}", ex.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // The next person still gets their email.
                _logger.LogError(ex, "A link to choose a new password could not be made.");
            }
        }
    }
}
