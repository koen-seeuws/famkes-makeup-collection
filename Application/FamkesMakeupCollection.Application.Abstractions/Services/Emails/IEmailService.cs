namespace FamkesMakeupCollection.Application.Abstractions.Services.Emails;

/// <summary>Sends emails.</summary>
public interface IEmailService
{
    /// <summary>Whether sending emails is set up. Without it, <see cref="SendAsync"/> always fails.</summary>
    bool IsConfigured { get; }

    /// <exception cref="EmailUnavailableException">The email could not be sent.</exception>
    Task SendAsync(EmailDto email, CancellationToken cancellationToken = default);
}
