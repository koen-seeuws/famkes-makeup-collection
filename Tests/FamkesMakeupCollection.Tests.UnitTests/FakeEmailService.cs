using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Keeps the emails that are sent, to check in a test.</summary>
internal sealed class FakeEmailService : IEmailService
{
    private readonly List<EmailDto> _sent = [];

    public IReadOnlyList<EmailDto> Sent => _sent;

    /// <summary>Why sending fails; it works when empty.</summary>
    public string? Problem { get; set; }

    public bool IsConfigured { get; set; } = true;

    public Task SendAsync(EmailDto email, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new EmailUnavailableException("Sending emails is not set up.");
        if (Problem is not null)
            throw new EmailUnavailableException(Problem);

        _sent.Add(email);
        return Task.CompletedTask;
    }
}

/// <summary>Links that a test can take apart again.</summary>
internal sealed class FakeAccountLinks : IAccountLinks
{
    public string ToRegister(string inviteToken) => $"https://app.example.com/register/{inviteToken}";

    public string ToConfirmEmail(string token) => $"https://app.example.com/confirm/{token}";

    public string ToConfirmEmailChange(string token) => $"https://app.example.com/confirm-change/{token}";

    public string ToUndoEmailChange(string token) => $"https://app.example.com/undo-email-change/{token}";

    public string ToResetPassword(string userId, string token) => $"https://app.example.com/reset/{userId}/{token}";
}
