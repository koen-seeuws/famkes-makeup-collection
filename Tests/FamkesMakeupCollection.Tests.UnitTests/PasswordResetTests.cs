using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ResetPassword;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Infrastructure.Identity;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Choosing a new password through the dispatcher, on an in-memory SQLite database.</summary>
public sealed class PasswordResetTests : IAsyncLifetime
{
    private const string Email = "alice@example.com";
    private const string OldPassword = "the old password";
    private const string NewPassword = "the new password";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeEmailService _emails = new();
    private readonly RecordedLogs _logs = new();
    private ServiceProvider _services = default!;

    private DataProtectionTokenProviderOptions LinkOptions =>
        _services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<IEmailService>(_emails);
        services.AddSingleton<IAccountLinks, FakeAccountLinks>();
        services.AddSingleton<IUserContext, NobodySignedIn>();
        services.AddMakeupCollectionApplicationServices();
        services.AddAccountServices(options => options.UseSqlite(_connection));
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.EnsureCreatedAsync();
        var alice = new AppUser { UserName = Email, Email = Email, FirstName = "Alice", LastName = "Example" };
        (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().CreateAsync(alice, OldPassword)).Succeeded.Should().BeTrue();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task A_forgotten_password_is_changed_with_the_link_from_the_email()
    {
        await AskAsync(" ALICE@example.com ");

        var email = _emails.Sent.Should().ContainSingle().Subject;
        email.To.Should().Be(Email);
        email.Subject.Should().Be("Choose a new password for Famke's Makeup Collection");
        email.Text.Should().Contain("Hi Alice Example,").And.Contain("for 60 minutes");
        var (userId, token) = LastLink();
        (await OpenAsync(userId, token))!.Email.Should().Be(Email);

        (await ResetAsync(userId, token)).Succeeded.Should().BeTrue();

        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
        (await HasPasswordAsync(OldPassword)).Should().BeFalse();
    }

    [Fact]
    public async Task A_link_works_only_once()
    {
        await AskAsync();
        var (userId, token) = LastLink();
        await ResetAsync(userId, token);

        (await OpenAsync(userId, token)).Should().BeNull();
        var again = await ResetAsync(userId, token, "yet another password");

        again.Errors.Should().Equal("This link is invalid, has expired or has already been used.");
        (await HasPasswordAsync(NewPassword)).Should().BeTrue();
    }

    [Fact]
    public void A_link_works_for_an_hour() => LinkOptions.TokenLifespan.Should().Be(TimeSpan.FromHours(1));

    [Fact]
    public async Task An_expired_link_does_not_work()
    {
        // Identity looks at the real clock, so this one has expired right away.
        LinkOptions.TokenLifespan = TimeSpan.FromMinutes(-1);
        await AskAsync();
        var (userId, token) = LastLink();

        (await OpenAsync(userId, token)).Should().BeNull();
        (await ResetAsync(userId, token)).Succeeded.Should().BeFalse();
        (await HasPasswordAsync(OldPassword)).Should().BeTrue();
    }

    [Theory]
    [InlineData("made-up")]
    [InlineData("%%%")]
    [InlineData("a")]
    public async Task A_made_up_link_does_not_work(string token)
    {
        await AskAsync();
        var (userId, realToken) = LastLink();

        (await OpenAsync(userId, token)).Should().BeNull();
        (await ResetAsync(userId, token)).Succeeded.Should().BeFalse();
        (await OpenAsync("somebody-else", realToken)).Should().BeNull();
        (await ResetAsync("somebody-else", realToken)).Succeeded.Should().BeFalse();
        (await HasPasswordAsync(OldPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task A_password_that_is_too_short_is_refused_and_leaves_the_link_usable()
    {
        await AskAsync();
        var (userId, token) = LastLink();

        var tooShort = await ResetAsync(userId, token, "short");

        tooShort.Errors.Should().ContainSingle().Which.Should().Contain("at least 10 characters");
        (await ResetAsync(userId, token)).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Nothing_is_sent_to_somebody_without_an_account()
    {
        await AskAsync("bob@example.com");

        _emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Asking_again_right_away_sends_nothing_new()
    {
        await AskAsync();
        _time.Advance(TimeSpan.FromMinutes(4));
        await AskAsync();
        _emails.Sent.Should().ContainSingle();

        _time.Advance(TimeSpan.FromMinutes(1));
        await AskAsync();
        _emails.Sent.Should().HaveCount(2);
    }

    [Fact]
    public async Task Asking_again_after_changing_the_password_sends_a_new_link()
    {
        await AskAsync();
        var (userId, token) = LastLink();
        await ResetAsync(userId, token);

        await AskAsync();

        _emails.Sent.Should().HaveCount(2);
    }

    [Fact]
    public async Task Asking_again_after_sending_failed_sends_the_link()
    {
        _emails.Problem = "Resend could not be reached.";
        await this.Awaiting(t => t.AskAsync()).Should().ThrowAsync<EmailUnavailableException>();

        _emails.Problem = null;
        await AskAsync();

        _emails.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task Choosing_a_new_password_ends_a_lockout()
    {
        await WithUserAsync((users, user) => users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5)));
        await AskAsync();
        var (userId, token) = LastLink();

        await ResetAsync(userId, token, "short");
        (await WithUserAsync((users, user) => users.IsLockedOutAsync(user))).Should().BeTrue("the password did not change");
        await ResetAsync(userId, token);

        (await WithUserAsync((users, user) => users.IsLockedOutAsync(user))).Should().BeFalse();
    }

    [Fact]
    public async Task What_happens_is_logged_without_anything_secret()
    {
        await AskAsync("bob@example.com");
        await AskAsync();
        await AskAsync();
        var (userId, token) = LastLink();
        await OpenAsync(userId, "made-up");
        await ResetAsync(userId, token);

        var messages = _logs.Entries.Select(e => e.Message).ToList();
        messages.Should().Contain(m => m.StartsWith("Somebody asked for a new password, but there is no account"));
        messages.Should().Contain(m => m.StartsWith($"User {userId} was emailed a link to choose a new password."));
        messages.Should().Contain(m => m.StartsWith($"User {userId} asked for a new password again."));
        messages.Should().Contain(m => m.StartsWith("Someone opened a link to choose a new password that is invalid"));
        messages.Should().Contain(m => m.StartsWith($"User {userId} chose a new password."));

        messages.Should().NotContain(m => m.Contains(token) || m.Contains(NewPassword) || m.Contains(OldPassword));
        messages.Should().NotContain(m => m.Contains("@example.com", StringComparison.OrdinalIgnoreCase));
    }

    private Task AskAsync(string email = Email) => Dispatcher.SendAsync(new SendPasswordResetCommand { Email = email });

    private Task<GetOpenPasswordResetQueryReply?> OpenAsync(string userId, string token) =>
        Dispatcher.QueryAsync(new GetOpenPasswordResetQuery { UserId = userId, Token = token });

    private Task<ResetPasswordCommandReply> ResetAsync(string userId, string token, string password = NewPassword) =>
        Dispatcher.SendAsync(new ResetPasswordCommand { UserId = userId, Token = token, Password = password });

    /// <summary>The account and token in the link of the last email.</summary>
    private (string UserId, string Token) LastLink()
    {
        var link = _emails.Sent[^1].Text.Split('\n', ' ').Single(word => word.StartsWith("https://"));
        return (link.Split('/')[^2], link.Split('/')[^1]);
    }

    private Task<bool> HasPasswordAsync(string password) => WithUserAsync((users, user) => users.CheckPasswordAsync(user, password));

    private async Task<T> WithUserAsync<T>(Func<UserManager<AppUser>, AppUser, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await action(users, (await users.FindByEmailAsync(Email))!);
    }

    private sealed class NobodySignedIn : IUserContext
    {
        public string UserId => throw new UnauthorizedAccessException("Nobody is signed in.");
        public bool IsAdmin => false;
    }
}
