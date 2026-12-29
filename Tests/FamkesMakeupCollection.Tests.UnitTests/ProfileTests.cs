using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeEmail;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeName;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePassword;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePreferences;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Commands.ResetPassword;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Commands.UndoEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCurrentUser;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProfile;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenEmailUndo;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Infrastructure.Identity;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Changing your own name, email address and password through the dispatcher, on an in-memory SQLite database.</summary>
public sealed class ProfileTests : IAsyncLifetime
{
    private const string Email = "alice@example.com";
    private const string NewEmail = "alice@home.example.com";
    private const string Password = "the old password";
    private const string NewPassword = "the new password";
    private const string BobsEmail = "bob@example.com";
    private const string InvalidLink = "This link is invalid, has expired or has already been used.";
    private const string WrongPassword = "Your current password is not right.";
    private const string TooManyAttempts = "Too many failed attempts. Try again in a few minutes.";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeEmailService _emails = new();
    private readonly RecordedLogs _logs = new();
    private readonly SignedInUser _user = new();
    private ServiceProvider _services = default!;
    private string _alice = default!;
    private string _bob = default!;

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<IEmailService>(_emails);
        services.AddSingleton<IAccountLinks, FakeAccountLinks>();
        services.AddSingleton<IUserContext>(_user);
        services.AddMakeupCollectionApplicationServices();
        services.AddAccountServices(options => options.UseSqlite(_connection));
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.EnsureCreatedAsync();
        _alice = await CreateAccountAsync("Alice", Email);
        _bob = await CreateAccountAsync("Bob", BobsEmail);
        _user.UserId = _alice;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    // ---- Name ----

    [Fact]
    public async Task A_name_is_changed_without_the_spaces_around_it()
    {
        await ChangeNameAsync(" Alicia ", " Sample ");

        var profile = await ProfileAsync();
        (profile.FirstName, profile.LastName, profile.Email).Should().Be(("Alicia", "Sample", Email));
        _user.UserId = _bob;
        (await ProfileAsync()).FirstName.Should().Be("Bob");
    }

    [Fact]
    public async Task A_name_needs_a_first_and_a_last_name_that_are_not_too_long()
    {
        (await ErrorsOfAsync(() => ChangeNameAsync(" ", new string('x', 101)))).Should().HaveCount(2);

        (await ProfileAsync()).FirstName.Should().Be("Alice");
    }

    // ---- Preferences ----

    [Fact]
    public async Task Capital_letters_in_names_are_off_until_somebody_turns_them_on_for_themselves()
    {
        (await CapitalisesNamesAsync()).Should().Be((false, false));

        await ChangePreferencesAsync(capitaliseNames: true);

        (await CapitalisesNamesAsync()).Should().Be((true, true));
        _user.UserId = _bob;
        (await CapitalisesNamesAsync()).Should().Be((false, false));

        _user.UserId = _alice;
        await ChangePreferencesAsync(capitaliseNames: false);
        (await CapitalisesNamesAsync()).Should().Be((false, false));
    }

    // ---- Password ----

    [Fact]
    public async Task A_password_is_changed_by_somebody_who_knows_the_current_one()
    {
        var stamp = (await AccountAsync(_alice)).SecurityStamp;

        await ChangePasswordAsync(Password, NewPassword);

        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
        (await HasPasswordAsync(Password)).Should().BeFalse();
        (await AccountAsync(_alice)).SecurityStamp.Should().NotBe(stamp, "it signs them out on other devices");
    }

    [Fact]
    public async Task A_password_is_not_changed_with_a_wrong_current_one_or_a_new_one_that_is_too_short()
    {
        (await ErrorsOfAsync(() => ChangePasswordAsync("a wrong password", NewPassword))).Should().Equal(WrongPassword);
        (await ErrorsOfAsync(() => ChangePasswordAsync(Password, "short")))
            .Should().ContainSingle().Which.Should().Contain("at least 10 characters");

        (await HasPasswordAsync(Password)).Should().BeTrue();
    }

    [Fact]
    public async Task Guessing_the_current_password_locks_the_account_like_signing_in_does()
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            (await ErrorsOfAsync(() => ChangePasswordAsync("a wrong password", NewPassword))).Should().Equal(WrongPassword);
            (await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail, "a wrong password"))).Should().Equal(WrongPassword);
        }

        (await ErrorsOfAsync(() => ChangePasswordAsync("a wrong password", NewPassword))).Should().Equal(TooManyAttempts);

        (await ErrorsOfAsync(() => ChangePasswordAsync(Password, NewPassword))).Should().Equal(TooManyAttempts);
        (await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail))).Should().Equal(TooManyAttempts);
        (await HasPasswordAsync(Password)).Should().BeTrue();
    }

    [Fact]
    public async Task The_right_password_forgets_the_earlier_wrong_ones()
    {
        for (var attempt = 1; attempt <= 4; attempt++)
            await ErrorsOfAsync(() => ChangePasswordAsync("a wrong password", NewPassword));

        await ChangePasswordAsync(Password, NewPassword);

        (await AccountAsync(_alice)).AccessFailedCount.Should().Be(0);
    }

    // ---- Email address ----

    [Fact]
    public async Task An_email_address_is_changed_once_it_is_confirmed()
    {
        var stamp = (await AccountAsync(_alice)).SecurityStamp;

        await ChangeEmailAsync($" {NewEmail} ");

        var email = _emails.Sent.Should().ContainSingle().Subject;
        email.To.Should().Be(NewEmail);
        email.Subject.Should().Be("Confirm your new email address for Famke's Makeup Collection");
        email.Text.Should().Contain("for 24 hours");
        var before = await ProfileAsync();
        (before.Email, before.UnconfirmedEmail).Should().Be((Email, NewEmail));
        (await AccountAsync(_alice)).UserName.Should().Be(Email);
        (await OpenAsync(LastToken()))!.Email.Should().Be(NewEmail);

        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();

        var after = await ProfileAsync();
        (after.Email, after.UnconfirmedEmail).Should().Be((NewEmail, null));
        var account = await AccountAsync(_alice);
        (account.UserName, account.EmailConfirmed).Should().Be((NewEmail, true));
        account.SecurityStamp.Should().NotBe(stamp, "it signs them out on other devices");
        (await FindByEmailAsync(NewEmail))!.Id.Should().Be(_alice);
        (await FindByEmailAsync(Email)).Should().BeNull();
        (await HasPasswordAsync(Password)).Should().BeTrue();
    }

    [Fact]
    public async Task The_old_address_is_told_once_the_new_one_is_confirmed()
    {
        await ChangeEmailAsync(NewEmail);
        await ConfirmAsync("made-up");
        _emails.Sent.Should().NotContain(e => e.To == Email);

        await ConfirmAsync(LastToken());
        await ConfirmAsync(LastToken());

        var email = _emails.Sent.Should().ContainSingle(e => e.To == Email).Subject;
        email.Subject.Should().Be("Your email address for Famke's Makeup Collection was changed");
        foreach (var contents in new[] { email.Text, WebUtility.HtmlDecode(email.Html) })
        {
            contents.Should().Contain("Wasn't this you?").And.Contain("Tell an administrator");
            // Nobody ever confirmed the old address, so it may be a typo, and somebody else's: that gets no link either.
            contents.Should().NotContain(NewEmail).And.NotContain("Alice").And.NotContain("href").And.NotContain("https://");
        }
    }

    [Fact]
    public async Task An_email_address_is_also_changed_when_the_old_one_cannot_be_told()
    {
        await ChangeEmailAsync(NewEmail);
        _emails.Problem = "The limit is reached.";

        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();

        (await ProfileAsync()).Email.Should().Be(NewEmail);
        _logs.Entries.Should().ContainSingle(e => e.Level == LogLevel.Error)
            .Which.Message.Should().StartWith($"The old email address of user {_alice} could not be told");
    }

    [Fact]
    public async Task An_email_address_is_not_changed_with_a_wrong_password()
    {
        (await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail, "a wrong password"))).Should().Equal(WrongPassword);

        _emails.Sent.Should().BeEmpty();
        (await ProfileAsync()).UnconfirmedEmail.Should().BeNull();
    }

    [Theory]
    [InlineData("", "Enter your new email address.")]
    [InlineData("alice", "Enter a valid email address.")]
    [InlineData("ALICE@example.com", "That is already your email address.")]
    [InlineData("Bob@Example.com", "Somebody already has an account with this email address.")]
    public async Task An_email_address_that_cannot_be_used_is_refused(string email, string expectedError)
    {
        (await ErrorsOfAsync(() => ChangeEmailAsync(email))).Should().Equal(expectedError);

        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task An_email_address_that_is_too_long_is_refused()
    {
        (await ErrorsOfAsync(() => ChangeEmailAsync(new string('x', 250) + "@example.com")))
            .Should().Equal("Keep the email address under 256 characters.");
    }

    [Fact]
    public async Task Without_emails_an_email_address_cannot_be_changed()
    {
        _emails.IsConfigured = false;

        (await ProfileAsync()).CanChangeEmail.Should().BeFalse();
        await this.Awaiting(t => t.ChangeEmailAsync(NewEmail)).Should().ThrowAsync<InvalidOperationException>();
        (await ProfileAsync()).UnconfirmedEmail.Should().BeNull();
    }

    [Fact]
    public async Task A_link_works_only_for_the_account_that_asked_for_it()
    {
        await ChangeEmailAsync(NewEmail);
        _user.UserId = _bob;

        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
        (await AccountAsync(_bob)).Email.Should().Be(BobsEmail);

        _user.UserId = _alice;
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task A_link_works_only_once()
    {
        await ChangeEmailAsync(NewEmail);
        await ConfirmAsync(LastToken());

        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
    }

    [Fact]
    public async Task An_expired_link_does_not_work()
    {
        await ChangeEmailAsync(NewEmail);
        _time.Advance(TimeSpan.FromDays(1));

        (await ProfileAsync()).UnconfirmedEmail.Should().BeNull();
        (await OpenAsync(LastToken())).Should().BeNull();
        (await ConfirmAsync(LastToken())).Errors.Should().Equal(InvalidLink);
        (await ProfileAsync()).Email.Should().Be(Email);
    }

    [Fact]
    public async Task A_mistyped_address_is_corrected_by_asking_again()
    {
        await ChangeEmailAsync("alcie@home.example.com");
        var wrongToken = LastToken();

        await ChangeEmailAsync(NewEmail);

        (await ProfileAsync()).UnconfirmedEmail.Should().Be(NewEmail);
        (await ConfirmAsync(wrongToken)).Errors.Should().Equal(InvalidLink);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
        (await ProfileAsync()).Email.Should().Be(NewEmail);
    }

    [Fact]
    public async Task Asking_for_the_same_address_again_right_away_sends_nothing_new()
    {
        await ChangeEmailAsync(NewEmail);
        _time.Advance(TimeSpan.FromSeconds(59));

        (await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail.ToUpperInvariant())))
            .Should().Equal("We just emailed a link to that address. Look in that inbox, or try again in a minute.");
        _emails.Sent.Should().ContainSingle();

        _time.Advance(TimeSpan.FromSeconds(1));
        await ChangeEmailAsync(NewEmail);
        _emails.Sent.Should().HaveCount(2);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Asking_again_after_sending_failed_sends_the_link()
    {
        _emails.Problem = "The example.com domain is not verified.";
        (await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail)))
            .Should().ContainSingle().Which.Should().StartWith("We could not send an email to that address").And.NotContain("domain");
        (await ProfileAsync()).UnconfirmedEmail.Should().BeNull();
        _emails.Problem = null;

        await ChangeEmailAsync(NewEmail);

        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task Of_two_people_who_want_the_same_address_the_first_to_confirm_gets_it()
    {
        await ChangeEmailAsync(NewEmail);
        var alicesToken = LastToken();
        _user.UserId = _bob;
        await ChangeEmailAsync(NewEmail);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();

        _user.UserId = _alice;
        (await ConfirmAsync(alicesToken)).Errors.Should().Equal("Somebody else has an account with this email address by now.");

        (await ProfileAsync()).Email.Should().Be(Email);
    }

    [Fact]
    public async Task A_link_to_choose_a_new_password_stops_working_once_the_email_address_changed()
    {
        await Dispatcher.SendAsync(new SendPasswordResetCommand { Email = Email });
        var resetToken = _emails.Sent[^1].Text.Split('\n', ' ').Single(word => word.StartsWith("https://")).Split('/')[^1];
        await ChangeEmailAsync(NewEmail);
        await ConfirmAsync(LastToken());

        (await Dispatcher.SendAsync(new ResetPasswordCommand { UserId = _alice, Token = resetToken, Password = NewPassword }))
            .Errors.Should().Equal(InvalidLink);

        // They don't have to wait to ask for another one, at the new address.
        await Dispatcher.SendAsync(new SendPasswordResetCommand { Email = NewEmail });
        _emails.Sent[^1].To.Should().Be(NewEmail);
        _emails.Sent[^1].Subject.Should().StartWith("Choose a new password");
    }

    // ---- Putting the old email address back ----

    [Fact]
    public async Task The_old_address_is_put_back_together_with_a_new_password()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);
        _emails.Sent[^1].To.Should().Be(Email);
        _emails.Sent[^1].Text.Should().Contain("for 7 days").And.NotContain(NewEmail).And.NotContain("administrator");
        var stamp = (await AccountAsync(_alice)).SecurityStamp;
        (await OpenUndoAsync(undoToken))!.Email.Should().Be(Email);

        (await UndoAsync(undoToken)).Succeeded.Should().BeTrue();

        var account = await AccountAsync(_alice);
        (account.Email, account.UserName, account.EmailConfirmed).Should().Be((Email, Email, true));
        account.SecurityStamp.Should().NotBe(stamp, "it signs out whoever changed it");
        (await FindByEmailAsync(NewEmail)).Should().BeNull();
        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
        (await HasPasswordAsync(Password)).Should().BeFalse();
        // The address that is replaced now hears about it too, but can't put itself back.
        _emails.Sent[^1].To.Should().Be(NewEmail);
        _emails.Sent[^1].Text.Should().NotContain("https://");
    }

    [Fact]
    public async Task An_undo_link_works_only_once()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);
        await UndoAsync(undoToken);

        (await OpenUndoAsync(undoToken)).Should().BeNull();
        (await UndoAsync(undoToken, "another new password")).Errors.Should().Equal(InvalidLink);
        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task An_undo_link_works_for_seven_days()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);

        _time.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));
        (await OpenUndoAsync(undoToken)).Should().NotBeNull();

        _time.Advance(TimeSpan.FromSeconds(1));
        (await OpenUndoAsync(undoToken)).Should().BeNull();
        (await UndoAsync(undoToken)).Errors.Should().Equal(InvalidLink);
        (await ProfileAsync()).Email.Should().Be(NewEmail);
    }

    [Fact]
    public async Task An_undo_link_still_works_after_choosing_a_password_that_is_too_short()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);

        (await UndoAsync(undoToken, "short")).Errors.Should().ContainSingle().Which.Should().Contain("at least 10 characters");
        (await ErrorsOfAsync(() => UndoAsync(undoToken, ""))).Should().Equal("Choose a password.");
        (await ProfileAsync()).Email.Should().Be(NewEmail);
        (await HasPasswordAsync(Password)).Should().BeTrue();

        (await UndoAsync(undoToken)).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Whoever_took_over_the_account_cannot_get_it_back_once_it_is_undone()
    {
        await ConfirmOldAddressAsync(_alice);
        var alicesUndo = await ChangeToAsync("thief@example.com");
        _time.Advance(TimeSpan.FromMinutes(5));
        var thiefsUndo = await ChangeToAsync("thief@home.example.com");
        await ChangeEmailAsync("thief@work.example.com");
        var thiefsChange = LastToken();
        await ChangePasswordAsync(Password, "a password of the thief");

        (await UndoAsync(alicesUndo)).Succeeded.Should().BeTrue();

        (await UndoAsync(thiefsUndo, "another new password")).Errors.Should().Equal(InvalidLink);
        (await ConfirmAsync(thiefsChange)).Errors.Should().Equal(InvalidLink);
        var profile = await ProfileAsync();
        (profile.Email, profile.UnconfirmedEmail).Should().Be((Email, null));
        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Whoever_took_over_the_account_cannot_stop_the_undo_with_a_link_of_their_own()
    {
        await ConfirmOldAddressAsync(_alice);
        var alicesUndo = await ChangeToAsync("thief@example.com");
        _time.Advance(TimeSpan.FromMinutes(5));
        var thiefsUndo = await ChangeToAsync("thief@home.example.com");
        (await UndoAsync(thiefsUndo, "a password of the thief")).Succeeded.Should().BeTrue();

        (await UndoAsync(alicesUndo)).Succeeded.Should().BeTrue();

        (await ProfileAsync()).Email.Should().Be(Email);
        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Undoing_lets_an_account_that_was_locked_sign_in_again()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);
        for (var attempt = 1; attempt <= 5; attempt++)
            await ErrorsOfAsync(() => ChangePasswordAsync("a wrong password", NewPassword));

        await UndoAsync(undoToken);

        var account = await AccountAsync(_alice);
        (account.LockoutEnd, account.AccessFailedCount).Should().Be((null, 0));
    }

    [Fact]
    public async Task An_old_address_that_somebody_else_has_by_now_is_not_put_back()
    {
        await ConfirmOldAddressAsync(_alice);
        var undoToken = await ChangeToAsync(NewEmail);
        _user.UserId = _bob;
        await ChangeToAsync(Email);

        (await UndoAsync(undoToken)).Errors.Should().Equal(
            "There is another account with this email address by now. Ask an administrator for help.");

        (await AccountAsync(_alice)).Email.Should().Be(NewEmail);
        (await HasPasswordAsync(Password)).Should().BeTrue();
        (await AccountAsync(_bob)).Email.Should().Be(Email);
    }

    [Fact]
    public async Task What_happens_is_logged_and_emailed_without_anything_secret()
    {
        await ChangeNameAsync("Alicia", "Sample");
        await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail, "a wrong password"));
        await ErrorsOfAsync(() => ChangeEmailAsync(BobsEmail));
        await ChangeEmailAsync(NewEmail);
        await ErrorsOfAsync(() => ChangeEmailAsync(NewEmail));
        await OpenAsync("made-up");
        await ConfirmAsync("made-up");
        await ConfirmAsync(LastToken());
        await ChangePasswordAsync(Password, NewPassword);
        await ChangeEmailAsync("alicia@example.com", NewPassword);
        await ConfirmAsync(LastToken());
        var undoToken = LastToken("undo-email-change");
        await UndoAsync("made-up", "yet another password");
        await UndoAsync(undoToken, "yet another password");

        var messages = _logs.Entries.Select(e => e.Message).ToList();
        messages.Should().Contain(m => m.StartsWith($"User {_alice} changed their name."));
        messages.Should().Contain(m => m.StartsWith($"User {_alice} filled in a wrong current password."));
        messages.Should().Contain(m => m.StartsWith($"User {_alice} asked for a new email address, and has to confirm it."));
        messages.Should().Contain(m => m.StartsWith($"User {_alice} confirmed their new email address."));
        messages.Should().Contain(m => m.StartsWith($"User {_alice} changed their password."));
        messages.Should().Contain(m => m.StartsWith($"The old email address of user {_alice} was put back"));

        messages.Should().NotContain(m => m.Contains(LastToken()) || m.Contains(undoToken));
        messages.Should().NotContain(m => m.Contains(Password) || m.Contains(NewPassword) || m.Contains("yet another password"));
        messages.Should().NotContain(m => m.Contains("example.com", StringComparison.OrdinalIgnoreCase) || m.Contains("Alicia"));
        // They may go to somebody else's address, so they don't say whose account it is about.
        _emails.Sent.Select(e => e.To).Should().Equal(NewEmail, Email, "alicia@example.com", NewEmail, "alicia@example.com");
        _emails.Sent.Should().OnlyContain(e => !e.Html.Contains("Alicia"));
        _emails.Sent[0].Html.Should().NotContain(Email);
    }

    private Task<GetMyProfileQueryReply> ProfileAsync() => Dispatcher.QueryAsync(new GetMyProfileQuery());

    private Task ChangeNameAsync(string firstName, string lastName) =>
        Dispatcher.SendAsync(new ChangeNameCommand { FirstName = firstName, LastName = lastName });

    private Task ChangePreferencesAsync(bool capitaliseNames) =>
        Dispatcher.SendAsync(new ChangePreferencesCommand { CapitaliseNames = capitaliseNames });

    /// <summary>What the profile page shows, and what the forms go by.</summary>
    private async Task<(bool InProfile, bool InForms)> CapitalisesNamesAsync() =>
        ((await ProfileAsync()).CapitaliseNames, (await Dispatcher.QueryAsync(new GetCurrentUserQuery())).CapitaliseNames);

    private Task ChangePasswordAsync(string currentPassword, string newPassword) =>
        Dispatcher.SendAsync(new ChangePasswordCommand { CurrentPassword = currentPassword, NewPassword = newPassword });

    private Task ChangeEmailAsync(string email, string password = Password) =>
        Dispatcher.SendAsync(new ChangeEmailCommand { Email = email, Password = password });

    private Task<GetOpenEmailChangeQueryReply?> OpenAsync(string token) =>
        Dispatcher.QueryAsync(new GetOpenEmailChangeQuery { Token = token });

    private Task<ConfirmEmailChangeCommandReply> ConfirmAsync(string token) =>
        Dispatcher.SendAsync(new ConfirmEmailChangeCommand { Token = token });

    /// <summary>Changes the email address of the signed-in user, and confirms it.</summary>
    /// <returns>The token in the link to put the old one back; empty when there is none.</returns>
    private async Task<string> ChangeToAsync(string email)
    {
        await ChangeEmailAsync(email);
        (await ConfirmAsync(LastToken())).Succeeded.Should().BeTrue();
        return _emails.Sent[^1].Text.Contains("https://") ? LastToken("undo-email-change") : string.Empty;
    }

    private Task<GetOpenEmailUndoQueryReply?> OpenUndoAsync(string token) =>
        Dispatcher.QueryAsync(new GetOpenEmailUndoQuery { Token = token });

    private Task<UndoEmailChangeCommandReply> UndoAsync(string token, string password = NewPassword) =>
        Dispatcher.SendAsync(new UndoEmailChangeCommand { Token = token, Password = password });

    /// <summary>As if they confirmed the email address they signed up with.</summary>
    private Task ConfirmOldAddressAsync(string userId) => WithUsersAsync(async users =>
    {
        var account = (await users.FindByIdAsync(userId))!;
        account.EmailConfirmed = true;
        return await users.UpdateAsync(account);
    });

    private static async Task<IReadOnlyList<string>> ErrorsOfAsync(Func<Task> change) =>
        (await change.Should().ThrowAsync<CommandValidationException>()).Which.Errors;

    /// <summary>The token in the last link to confirm a new email address, or to another page.</summary>
    private string LastToken(string page = "confirm-change") => _emails.Sent
        .SelectMany(email => email.Text.Split('\n', ' '))
        .Last(word => word.StartsWith($"https://app.example.com/{page}/")).Split('/')[^1];

    private Task<string> CreateAccountAsync(string firstName, string email) => WithUsersAsync(async users =>
    {
        var account = new AppUser { UserName = email, Email = email, FirstName = firstName, LastName = "Example" };
        (await users.CreateAsync(account, Password)).Succeeded.Should().BeTrue();
        return account.Id;
    });

    private Task<AppUser> AccountAsync(string userId) => WithUsersAsync(async users => (await users.FindByIdAsync(userId))!);

    private Task<AppUser?> FindByEmailAsync(string email) => WithUsersAsync(users => users.FindByEmailAsync(email));

    private Task<bool> HasPasswordAsync(string password) =>
        WithUsersAsync(async users => await users.CheckPasswordAsync((await users.FindByIdAsync(_alice))!, password));

    private async Task<T> WithUsersAsync<T>(Func<UserManager<AppUser>, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
    }

    private sealed class SignedInUser : IUserContext
    {
        public string UserId { get; set; } = string.Empty;
        public bool IsAdmin => false;
    }
}
