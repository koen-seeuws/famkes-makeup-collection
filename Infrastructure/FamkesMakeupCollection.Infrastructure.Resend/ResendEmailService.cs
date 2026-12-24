using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using Resend;

namespace FamkesMakeupCollection.Infrastructure.Resend;

/// <summary>Sends emails with Resend.</summary>
/// <remarks>Logs Resend's id of an email only, to find it on https://resend.com/emails: links in emails give access.</remarks>
internal sealed class ResendEmailService(IResend resend, IOptions<ResendOptions> options, ILogger<ResendEmailService> logger)
    : IEmailService
{
    public bool IsConfigured => options.Value.IsConfigured;

    public async Task SendAsync(EmailDto email, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new EmailUnavailableException(
                "Sending emails is not set up yet. Configure Resend:ApiKey and Resend:From to send them.");

        var message = new EmailMessage
        {
            From = options.Value.From!,
            To = email.To,
            Subject = email.Subject,
            TextBody = email.Text,
            HtmlBody = email.Html
        };

        try
        {
            var response = await resend.EmailSendAsync(message, cancellationToken);
            logger.LogInformation("Resend accepted email {EmailId}.", response.Content);
        }
        catch (ResendException ex)
        {
            throw new EmailUnavailableException(Explain(ex), ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new EmailUnavailableException("Resend took too long to send the email. Try again later.", ex);
        }
    }

    private static string Explain(ResendException exception) => exception switch
    {
        { StatusCode: null } => "Resend could not be reached. Try again later.",
        { ErrorType: ErrorType.DailyQuotaExceeded or ErrorType.MonthlyQuotaExceeded } =>
            "No more emails can be sent with this Resend account for now: its limit is reached.",
        { StatusCode: HttpStatusCode.TooManyRequests } =>
            "Resend is receiving too many requests right now. Try again in a moment.",
        { StatusCode: HttpStatusCode.Unauthorized } or { ErrorType: ErrorType.InvalidApiKey } =>
            "Resend refused the API key. Check Resend:ApiKey.",
        // E.g. a domain that is not verified yet: Resend explains what to do.
        _ => $"Resend could not send the email: {exception.Message}"
    };
}
