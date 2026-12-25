using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions.Commands.UndoEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;

namespace FamkesMakeupCollection.Application.Business.Emails;

/// <summary>Tells the old email address of an account that it was changed, so people find out when somebody else did it.</summary>
public class OldAddressNotifier
{
    private readonly IEmailService _emails;
    private readonly IAccountLinks _links;
    private readonly ILogger<OldAddressNotifier> _logger;

    public OldAddressNotifier(IEmailService emails, IAccountLinks links, ILogger<OldAddressNotifier> logger)
    {
        _emails = emails;
        _links = links;
        _logger = logger;
    }

    /// <summary>
    /// Only logs it when this fails, and can't be cancelled: the email address is changed by now, also when whoever changed
    /// it doesn't wait for this.
    /// </summary>
    /// <param name="before">The account with its old email address.</param>
    /// <param name="undoToken">To put that address back with, if whoever reads its emails may do so.</param>
    public async Task NotifyAsync(AccountDto before, string? undoToken)
    {
        var undoLink = undoToken is null ? null : _links.ToUndoEmailChange(undoToken);
        try
        {
            await _emails.SendAsync(AccountEmails.EmailChanged(before.Email, undoLink, UndoEmailChangeCommand.ValidFor), CancellationToken.None);
        }
        catch (EmailUnavailableException ex)
        {
            _logger.LogError(ex, "The old email address of user {UserId} could not be told that it was changed: {Reason}",
                before.UserId, ex.Message);
        }
    }
}
