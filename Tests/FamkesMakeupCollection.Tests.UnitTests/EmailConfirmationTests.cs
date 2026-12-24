using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmail;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateFirstAdminInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RevokeInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailConfirmation;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenInvite;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetUsers;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Infrastructure.Identity;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Confirming an email address after signing up, through the dispatcher, on an in-memory SQLite database.</summary>
public sealed class EmailConfirmationTests : IAsyncLifetime
{
    private const string Email = "alice@example.com";
    private const string Password = "a long enough password";
    private const string InvalidLink = "This link is invalid, has expired or has already been used.";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeEmailService _emails = new();
    private readonly RecordedLogs _logs = new();
    private ServiceProvider _services = default!;

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<IEmailService>(_emails);
        services.AddSingleton<IAccountLinks, FakeAccountLinks>();
        services.AddSingleton<IUserContext, Administrator>();
        services.AddMakeupCollectionApplicationServices();
        services.AddAccountServices(options => options.UseSqlite(_connection));
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Somebody_with_only_a_link_gets_an_account_once_they_confirm_their_email_address()
    {
        var invite = await CreateInviteAsync();

        var signedUp = await SignUpAsync(invite, " alice@example.com ");

        signedUp.Succeeded.Should().BeTrue();
        signedUp.UserId.Should().BeNull();
        (await Dispatcher.QueryAsync(new GetUsersQuery())).Should().BeEmpty();
        (await InviteAsync()).Status.Should().Be(InviteStatus.Open);
        var email = _emails.Sent.Should().ContainSingle().Subject;
        email.To.Should().Be(Email);
        email.Subject.Should().Be("Confirm your email address for Famke's Makeup Collection");
        email.Text.Should().Contain("for 24 hours");
        (await OpenAsync(LastToken()))!.Email.Should().Be(Email);

        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();

        var user = (await FindUserAsync(Email))!;
        (user.FirstName, user.LastName, user.EmailConfirmed).Should().Be(("Alice", "Example", true));
        (await HasPasswordAsync(Email, Password)).Should().BeTrue();
        (await InviteAsync()).Status.Should().Be(InviteStatus.Used);
        (await InviteAsync()).RedeemedBy.Should().Be(Email);
    }

    [Fact]
    public async Task Somebody_who_was_emailed_their_invite_has_nothing_to_confirm()
    {
        var invite = await EmailInviteAsync(Email);

        var signedUp = await SignUpAsync(invite, "Alice@Example.com");

        signedUp.UserId.Should().NotBeNull();
        (await FindUserAsync(Email))!.EmailConfirmed.Should().BeTrue();
        _emails.Sent.Should().ContainSingle("only the invite is emailed");
    }

    [Fact]
    public async Task Somebody_who_changes_the_address_they_were_invited_on_has_to_confirm_it()
    {
        var invite = await EmailInviteAsync(Email);

        var signedUp = await SignUpAsync(invite, "alice@home.example.com");

        signedUp.UserId.Should().BeNull();
        _emails.Sent[^1].To.Should().Be("alice@home.example.com");
    }

    [Fact]
    public async Task An_invite_that_could_not_be_emailed_does_not_confirm_the_address()
    {
        _emails.Problem = "Resend could not be reached.";
        var invite = await EmailInviteAsync(Email);
        _emails.Problem = null;

        (await SignUpAsync(invite)).UserId.Should().BeNull();

        _emails.Sent.Should().ContainSingle().Which.Subject.Should().StartWith("Confirm your email address");
    }

    [Fact]
    public async Task Without_emails_nobody_has_to_confirm_anything()
    {
        _emails.IsConfigured = false;

        (await SignUpAsync(await CreateInviteAsync())).UserId.Should().NotBeNull();

        (await FindUserAsync(Email))!.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task The_first_administrator_confirms_their_address_too()
    {
        var invite = (await Dispatcher.SendAsync(new CreateFirstAdminInviteCommand { ValidFor = TimeSpan.FromDays(1) }))!.Token;
        await SignUpAsync(invite);
        // Without a confirmed administrator, a restart of the server offers the link again.
        (await IsAdminNeededAsync()).Should().BeTrue();

        await ConfirmAsync(LastToken());

        (await Dispatcher.QueryAsync(new GetUsersQuery())).Should().ContainSingle().Which.IsAdmin.Should().BeTrue();
        (await IsAdminNeededAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task A_mistyped_address_is_corrected_by_signing_up_again()
    {
        var invite = await CreateInviteAsync();
        await SignUpAsync(invite, "alcie@example.com");
        var wrongToken = LastToken();
        var unconfirmed = (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = invite }))!.Unconfirmed!;
        (unconfirmed.FirstName, unconfirmed.LastName, unconfirmed.Email).Should().Be(("Alice", "Example", "alcie@example.com"));

        (await SignUpAsync(invite)).Succeeded.Should().BeTrue();

        (await OpenAsync(wrongToken)).Should().BeNull();
        (await ConfirmAsync(wrongToken)).Errors.Should().Equal(InvalidLink);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
        (await Dispatcher.QueryAsync(new GetUsersQuery())).Should().ContainSingle().Which.Email.Should().Be(Email);
    }

    [Fact]
    public async Task Signing_up_again_right_away_with_the_same_address_sends_nothing_new()
    {
        var invite = await CreateInviteAsync();
        await SignUpAsync(invite);
        _time.Advance(TimeSpan.FromSeconds(59));

        var again = await SignUpAsync(invite, "ALICE@example.com");

        again.Errors.Should().Equal($"We just emailed a link to {Email}. Look in that inbox, or try again in a minute.");
        _emails.Sent.Should().ContainSingle();

        _time.Advance(TimeSpan.FromSeconds(1));
        (await SignUpAsync(invite)).Succeeded.Should().BeTrue();
        _emails.Sent.Should().HaveCount(2);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Signing_up_again_after_sending_failed_sends_the_link()
    {
        var invite = await CreateInviteAsync();
        _emails.Problem = "The example.com domain is not verified.";
        var failed = await SignUpAsync(invite);
        _emails.Problem = null;

        failed.Errors.Should().ContainSingle().Which.Should().StartWith($"We could not send an email to {Email}").And.NotContain("domain");
        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = invite }))!.Unconfirmed.Should().BeNull();
        (await SignUpAsync(invite)).Succeeded.Should().BeTrue();
        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task What_is_wrong_is_said_before_an_email_is_sent()
    {
        _emails.IsConfigured = false;
        await SignUpAsync(await CreateInviteAsync());
        _emails.IsConfigured = true;
        var invite = await CreateInviteAsync();

        (await SignUpAsync(invite)).Errors.Should().ContainSingle().Which.Should().Contain("taken");
        (await SignUpAsync(invite, "bob@example.com", "short")).Errors.Should().ContainSingle().Which.Should().Contain("at least 10 characters");

        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_link_works_only_once()
    {
        await SignUpAsync(await CreateInviteAsync());
        await ConfirmAsync(LastToken());

        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
    }

    [Fact]
    public async Task A_link_works_for_a_day_even_if_the_invite_expires_sooner()
    {
        await SignUpAsync(await CreateInviteAsync(TimeSpan.FromHours(1)));
        _time.Advance(TimeSpan.FromHours(23));

        (await OpenAsync(LastToken())).Should().NotBeNull();
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task An_expired_link_does_not_work_but_the_invite_still_does()
    {
        var invite = await CreateInviteAsync();
        await SignUpAsync(invite);
        _time.Advance(TimeSpan.FromDays(1));

        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = invite }))!.Unconfirmed.Should().BeNull();
        await SignUpAsync(invite);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task A_revoked_invite_cannot_be_confirmed()
    {
        await SignUpAsync(await CreateInviteAsync());

        await Dispatcher.SendAsync(new RevokeInviteCommand { Id = (await InviteAsync()).Id });

        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
        (await FindUserAsync(Email)).Should().BeNull();
    }

    [Fact]
    public async Task Of_two_people_with_the_same_address_the_first_to_confirm_gets_the_account()
    {
        await SignUpAsync(await CreateInviteAsync(), Email, "the password of Mallory");
        var mallorysToken = LastToken();
        await SignUpAsync(await CreateInviteAsync());

        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();

        (await ConfirmAsync(mallorysToken)).Errors.Should().ContainSingle().Which.Should().Contain("taken");
        (await HasPasswordAsync(Email, Password)).Should().BeTrue();
    }

    [Fact]
    public async Task Somebody_who_still_has_to_confirm_cannot_ask_for_a_new_password_and_can_still_be_invited()
    {
        await SignUpAsync(await CreateInviteAsync());

        await Dispatcher.SendAsync(new SendPasswordResetCommand { Email = Email });
        _emails.Sent.Should().ContainSingle("there is no account yet");

        (await SignUpAsync(await EmailInviteAsync(Email))).UserId.Should().NotBeNull();
    }

    [Fact]
    public async Task People_who_never_confirmed_are_forgotten()
    {
        await SignUpAsync(await CreateInviteAsync());
        _time.Advance(TimeSpan.FromDays(1));

        await SignUpAsync(await CreateInviteAsync(), "bob@example.com");

        await using var scope = _services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Registrations.ToListAsync())
            .Should().ContainSingle().Which.Email.Should().Be("bob@example.com");
    }

    [Fact]
    public async Task What_happens_is_logged_and_emailed_without_anything_secret()
    {
        var invite = await CreateInviteAsync();
        await SignUpAsync(invite);
        await SignUpAsync(invite);
        await OpenAsync("made-up");
        await ConfirmAsync("made-up");
        await ConfirmAsync(LastToken());

        var messages = _logs.Entries.Select(e => e.Message).ToList();
        messages.Should().Contain(m => m.StartsWith("Somebody signed up with invite 1, and has to confirm their email address."));
        messages.Should().Contain(m => m.StartsWith("Somebody signed up with invite 1 again, too soon after the last time."));
        messages.Should().Contain(m => m.StartsWith("Someone opened a link to confirm an email address that is invalid"));
        messages.Should().Contain(m => m.StartsWith("No email address was confirmed: the link is invalid"));
        messages.Should().Contain(m => m.Contains("was created with invite 1 (admin: False, confirmed email: True)."));

        messages.Should().NotContain(m => m.Contains(invite) || m.Contains(LastToken()) || m.Contains(Password));
        messages.Should().NotContain(m => m.Contains("@example.com", StringComparison.OrdinalIgnoreCase));
        // It may go to somebody else's address, so nobody can use it to send them a message of their own.
        _emails.Sent.Should().ContainSingle().Which.Html.Should().NotContain("Alice");
    }

    private async Task<string> CreateInviteAsync(TimeSpan? validFor = null) =>
        (await Dispatcher.SendAsync(new CreateInviteCommand { ValidFor = validFor ?? TimeSpan.FromDays(7) })).Token;

    private async Task<string> EmailInviteAsync(string email) =>
        (await Dispatcher.SendAsync(new CreateInviteCommand { Email = email, ValidFor = TimeSpan.FromDays(7) })).Token;

    private async Task<GetInvitesQueryReply> InviteAsync() =>
        (await Dispatcher.QueryAsync(new GetInvitesQuery())).Should().ContainSingle().Subject;

    private Task<RedeemInviteCommandReply> SignUpAsync(string invite, string email = Email, string password = Password) =>
        Dispatcher.SendAsync(new RedeemInviteCommand
        {
            Token = invite, FirstName = "Alice", LastName = "Example", Email = email, Password = password
        });

    private Task<GetOpenEmailConfirmationQueryReply?> OpenAsync(string token) =>
        Dispatcher.QueryAsync(new GetOpenEmailConfirmationQuery { Token = token });

    private Task<ConfirmEmailCommandReply> ConfirmAsync(string token) =>
        Dispatcher.SendAsync(new ConfirmEmailCommand { Token = token });

    /// <summary>The token in the link of the last email.</summary>
    private string LastToken() =>
        _emails.Sent[^1].Text.Split('\n', ' ').Single(word => word.StartsWith("https://app.example.com/confirm/")).Split('/')[^1];

    private async Task<bool> IsAdminNeededAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return !await scope.ServiceProvider.GetRequiredService<IAccountService>().HasAdminAsync();
    }

    private async Task<AppUser?> FindUserAsync(string email)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email);
    }

    private async Task<bool> HasPasswordAsync(string email, string password)
    {
        await using var scope = _services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.CheckPasswordAsync((await users.FindByEmailAsync(email))!, password);
    }

    private sealed class Administrator : IUserContext
    {
        public string UserId => "admin-id";
        public bool IsAdmin => true;
    }
}
