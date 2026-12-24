using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeEmail;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Application.Business.Emails;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ChangeEmail;

/// <remarks>Its errors don't repeat the email address, as the reason why a request is refused is logged.</remarks>
[NonTransactional]
public class ChangeEmailCommandHandler : ICommandHandler<ChangeEmailCommand>
{
    private readonly IAccountService _accounts;
    private readonly IAccountLinks _links;
    private readonly IEmailService _emails;
    private readonly IUserContext _userContext;
    private readonly ILogger<ChangeEmailCommandHandler> _logger;

    public ChangeEmailCommandHandler(IAccountService accounts, IAccountLinks links, IEmailService emails,
        IUserContext userContext, ILogger<ChangeEmailCommandHandler> logger)
    {
        _accounts = accounts;
        _links = links;
        _emails = emails;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(ChangeEmailCommand command, CancellationToken cancellationToken)
    {
        if (!_emails.IsConfigured)
            throw new InvalidOperationException(
                "This app isn't set up to send emails yet, so you can't confirm a new email address.");

        var email = command.Email.Trim();
        var result = await _accounts.CreateEmailChangeAsync(_userContext.UserId, email, command.Password, cancellationToken);
        if (result.ConfirmationToken is not { } token)
            throw new CommandValidationException(result.Errors);

        try
        {
            await _emails.SendAsync(
                AccountEmails.ConfirmEmailChange(email, _links.ToConfirmEmailChange(token), ChangeEmailCommand.ConfirmWithin),
                cancellationToken);
        }
        catch (EmailUnavailableException ex)
        {
            // What went wrong is for administrators, so it is only logged.
            _logger.LogError(ex, "A link to confirm a new email address could not be emailed: {Reason}", ex.Message);

            // So they can try again right away.
            await _accounts.ForgetEmailChangeAsync(token, cancellationToken);
            throw new CommandValidationException(
                ["We could not send an email to that address, to confirm that it's yours. Check it, or try again later."]);
        }
    }
}
