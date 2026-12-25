using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>
/// Accounts, roles and invites (ASP.NET Core Identity), plus the data protection keys that sign the login cookies,
/// so sign-ins survive restarts. Lives in the same database as the makeup collections, in its own tables.
/// </summary>
public sealed class AccountsDbContext : IdentityDbContext<AppUser>, IDataProtectionKeyContext
{
    public AccountsDbContext(DbContextOptions<AccountsDbContext> options) : base(options)
    {
    }

    public DbSet<Invite> Invites => Set<Invite>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<EmailChange> EmailChanges => Set<EmailChange>();
    public DbSet<PreviousEmail> PreviousEmails => Set<PreviousEmail>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
            user.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Invite>(invite =>
        {
            invite.ToTable("Invites");
            invite.HasKey(i => i.Id);
            invite.Property(i => i.TokenHash).HasMaxLength(64).IsRequired();
            invite.HasIndex(i => i.TokenHash).IsUnique();
            invite.Property(i => i.Note).HasMaxLength(200);
            invite.Property(i => i.Email).HasMaxLength(256);
            invite.Property(i => i.CreatedBy).HasMaxLength(256).IsRequired();
            invite.Property(i => i.RedeemedBy).HasMaxLength(256);
            invite.HasOne(i => i.Registration).WithOne().HasForeignKey<Registration>(r => r.InviteId);
        });

        builder.Entity<Registration>(registration =>
        {
            registration.ToTable("Registrations");
            registration.HasKey(r => r.InviteId);
            // Of two people who sign up again at the same time, only one succeeds.
            registration.Property(r => r.TokenHash).HasMaxLength(64).IsRequired().IsConcurrencyToken();
            registration.HasIndex(r => r.TokenHash).IsUnique();
            registration.Property(r => r.FirstName).HasMaxLength(100).IsRequired();
            registration.Property(r => r.LastName).HasMaxLength(100).IsRequired();
            registration.Property(r => r.Email).HasMaxLength(256).IsRequired();
        });

        builder.Entity<EmailChange>(change =>
        {
            change.ToTable("EmailChanges");
            change.HasKey(c => c.UserId);
            change.HasOne<AppUser>().WithOne().HasForeignKey<EmailChange>(c => c.UserId);
            // Of two changes of the same account at the same time, only one succeeds.
            change.Property(c => c.TokenHash).HasMaxLength(64).IsRequired().IsConcurrencyToken();
            change.HasIndex(c => c.TokenHash).IsUnique();
            change.Property(c => c.Email).HasMaxLength(256).IsRequired();
        });

        builder.Entity<PreviousEmail>(previous =>
        {
            previous.ToTable("PreviousEmails");
            previous.HasKey(p => p.TokenHash);
            previous.HasOne<AppUser>().WithMany().HasForeignKey(p => p.UserId);
            previous.Property(p => p.TokenHash).HasMaxLength(64);
            previous.Property(p => p.Email).HasMaxLength(256).IsRequired();
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Everything is stored in UTC; SQLite forgets the kind, so restore it when reading.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter()
        : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
            v => v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
