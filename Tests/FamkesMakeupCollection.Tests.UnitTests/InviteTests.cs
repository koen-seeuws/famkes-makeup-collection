using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateFirstAdminInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Commands.RevokeInvite;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenInvite;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetUsers;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Infrastructure.Identity;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>The invite use cases through the dispatcher, on an in-memory SQLite database.</summary>
public sealed class InviteTests : IAsyncLifetime
{
    private const string Password = "a long enough password";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeUserContext _user = new() { UserId = "admin-id", IsAdmin = true };
    private readonly RecordedLogs _logs = new();
    private ServiceProvider _services = default!;

    private IUseCaseDispatcher Dispatcher => _services.GetRequiredService<IUseCaseDispatcher>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<IUserContext>(_user);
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
    public async Task An_invite_creates_exactly_one_account()
    {
        var token = await CreateInviteAsync();

        var first = await RedeemAsync(token, "alice@example.com");
        var second = await RedeemAsync(token, "bob@example.com");

        first.Succeeded.Should().BeTrue();
        second.Succeeded.Should().BeFalse();
        (await FindUserAsync("bob@example.com")).Should().BeNull();

        var invite = (await Dispatcher.QueryAsync(new GetInvitesQuery())).Should().ContainSingle().Subject;
        invite.Status.Should().Be(InviteStatus.Used);
        invite.RedeemedBy.Should().Be("alice@example.com");
        invite.CreatedBy.Should().Be("admin-id");
    }

    [Fact]
    public async Task An_expired_invite_cannot_be_used()
    {
        var token = await CreateInviteAsync(TimeSpan.FromDays(1));
        _time.Advance(TimeSpan.FromDays(1) + TimeSpan.FromSeconds(1));

        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = token })).Should().BeNull();
        (await RedeemAsync(token, "alice@example.com")).Succeeded.Should().BeFalse();
        (await Dispatcher.QueryAsync(new GetInvitesQuery())).Should().ContainSingle()
            .Which.Status.Should().Be(InviteStatus.Expired);
    }

    [Fact]
    public async Task A_revoked_invite_cannot_be_used_or_revoked_again()
    {
        var token = await CreateInviteAsync();
        var invite = (await Dispatcher.QueryAsync(new GetInvitesQuery())).Should().ContainSingle().Subject;

        await Dispatcher.SendAsync(new RevokeInviteCommand { Id = invite.Id });

        (await RedeemAsync(token, "alice@example.com")).Succeeded.Should().BeFalse();
        await Dispatcher.Awaiting(d => d.SendAsync(new RevokeInviteCommand { Id = invite.Id }))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task A_failed_registration_leaves_the_invite_usable()
    {
        var token = await CreateInviteAsync();

        var tooShort = await Dispatcher.SendAsync(new RedeemInviteCommand
        {
            Token = token, FirstName = "Alice", LastName = "Example", Email = "alice@example.com", Password = "short"
        });
        var retried = await RedeemAsync(token, "alice@example.com");

        tooShort.Succeeded.Should().BeFalse();
        tooShort.Errors.Should().NotBeEmpty();
        retried.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task An_unknown_token_is_rejected()
    {
        await CreateInviteAsync();

        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = "not-a-real-token" })).Should().BeNull();
        (await RedeemAsync("not-a-real-token", "alice@example.com")).Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Only_administrators_can_manage_invites_and_see_users()
    {
        var token = await CreateInviteAsync();
        var invite = (await Dispatcher.QueryAsync(new GetInvitesQuery())).Should().ContainSingle().Subject;
        _user.IsAdmin = false;

        await this.Awaiting(t => t.CreateInviteAsync(null)).Should().ThrowAsync<UnauthorizedAccessException>();
        await Dispatcher.Awaiting(d => d.SendAsync(new RevokeInviteCommand { Id = invite.Id }))
            .Should().ThrowAsync<UnauthorizedAccessException>();
        await Dispatcher.Awaiting(d => d.QueryAsync(new GetInvitesQuery())).Should().ThrowAsync<UnauthorizedAccessException>();
        await Dispatcher.Awaiting(d => d.QueryAsync(new GetUsersQuery())).Should().ThrowAsync<UnauthorizedAccessException>();

        // Opening and using a link needs no signed-in user at all.
        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = token })).Should().NotBeNull();
        (await RedeemAsync(token, "alice@example.com")).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task An_email_address_can_only_have_one_account()
    {
        await RedeemAsync(await CreateInviteAsync(), "alice@example.com");

        var duplicate = await RedeemAsync(await CreateInviteAsync(), "ALICE@example.com");

        duplicate.Succeeded.Should().BeFalse();
        duplicate.Errors.Should().ContainSingle().Which.Should().Contain("taken");
    }

    [Fact]
    public async Task Names_are_required()
    {
        var token = await CreateInviteAsync();

        var rejected = await Dispatcher.Awaiting(d => d.SendAsync(new RedeemInviteCommand
            {
                Token = token, FirstName = " ", LastName = "User", Email = "a@example.com", Password = Password
            }))
            .Should().ThrowAsync<CommandValidationException>();

        rejected.Which.Errors.Should().ContainSingle().Which.Should().Be("First Name is required.");
        (await FindUserAsync("a@example.com")).Should().BeNull();
    }

    [Fact]
    public async Task Redeeming_replies_with_the_new_account_id()
    {
        var result = await RedeemAsync(await CreateInviteAsync(), "alice@example.com");

        result.UserId.Should().Be((await FindUserAsync("alice@example.com"))!.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    public async Task An_invite_must_be_valid_for_up_to_90_days(int days)
    {
        await this.Awaiting(t => t.CreateInviteAsync(TimeSpan.FromDays(days))).Should().ThrowAsync<CommandValidationException>();
    }

    [Fact]
    public async Task The_first_admin_invite_makes_an_administrator_and_is_not_offered_again()
    {
        var token = (await Dispatcher.SendAsync(new CreateFirstAdminInviteCommand { ValidFor = TimeSpan.FromDays(1) }))?.Token;
        token.Should().NotBeNull();
        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = token! }))!.GrantsAdmin.Should().BeTrue();

        (await RedeemAsync(token!, "owner@example.com")).Succeeded.Should().BeTrue();

        var owner = (await Dispatcher.QueryAsync(new GetUsersQuery())).Should().ContainSingle().Subject;
        owner.Email.Should().Be("owner@example.com");
        (owner.FirstName, owner.LastName).Should().Be(("Test", "User"));
        owner.IsAdmin.Should().BeTrue();
        (await Dispatcher.SendAsync(new CreateFirstAdminInviteCommand { ValidFor = TimeSpan.FromDays(1) })).Should().BeNull();
    }

    [Fact]
    public async Task A_new_first_admin_invite_revokes_the_previous_one()
    {
        var first = (await Dispatcher.SendAsync(new CreateFirstAdminInviteCommand { ValidFor = TimeSpan.FromDays(1) }))?.Token;
        var second = (await Dispatcher.SendAsync(new CreateFirstAdminInviteCommand { ValidFor = TimeSpan.FromDays(1) }))?.Token;

        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = first! })).Should().BeNull();
        (await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = second! })).Should().NotBeNull();
    }

    [Fact]
    public async Task A_normal_invite_does_not_make_an_administrator()
    {
        var token = await CreateInviteAsync();
        await RedeemAsync(token, "alice@example.com");

        (await Dispatcher.QueryAsync(new GetUsersQuery())).Should().ContainSingle()
            .Which.IsAdmin.Should().BeFalse();
    }

    [Fact]
    public async Task What_happens_to_invites_and_accounts_is_logged_without_anything_secret()
    {
        const string email = "alice@example.com";
        var token = await CreateInviteAsync();
        var otherToken = await CreateInviteAsync();

        (await RedeemAsync("not-a-real-token", email)).Succeeded.Should().BeFalse();
        await Dispatcher.QueryAsync(new GetOpenInviteQuery { Token = "not-a-real-token" });
        var account = (await RedeemAsync(token, email)).UserId;
        (await RedeemAsync(otherToken, email)).Succeeded.Should().BeFalse("she has an account already");

        var messages = _logs.Entries.Select(e => e.Message).ToList();
        messages.Should().Contain(m => m.StartsWith("Invite 1 was created by admin-id."));
        messages.Should().Contain(m => m.StartsWith($"Account {account} was created with invite 1"));
        messages.Should().Contain(m => m.StartsWith("No account was created with invite 2: DuplicateUserName"));
        messages.Should().Contain(m => m.StartsWith("Someone opened an invite link that is invalid"));
        messages.Should().Contain(m => m.StartsWith("RedeemInviteCommand took"));

        messages.Should().NotContain(m => m.Contains(token) || m.Contains(otherToken) || m.Contains("not-a-real-token"));
        messages.Should().NotContain(m => m.Contains(Password));
        messages.Should().NotContain(m => m.Contains(email, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string> CreateInviteAsync(TimeSpan? validFor = null) =>
        (await Dispatcher.SendAsync(new CreateInviteCommand { Note = "test", ValidFor = validFor ?? TimeSpan.FromDays(7) }))
        .Token;

    private Task<RedeemInviteCommandReply> RedeemAsync(string token, string email) =>
        Dispatcher.SendAsync(new RedeemInviteCommand
        {
            Token = token, FirstName = "Test", LastName = "User", Email = email, Password = Password
        });

    private async Task<AppUser?> FindUserAsync(string email)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email);
    }

    private sealed class FakeUserContext : IUserContext
    {
        public required string UserId { get; init; }
        public bool IsAdmin { get; set; }
    }

    private sealed class FakeTime(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
