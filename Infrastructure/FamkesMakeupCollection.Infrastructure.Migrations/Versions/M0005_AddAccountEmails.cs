using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>Who an invite was emailed to, and when somebody was last emailed a link to choose a new password.</summary>
[Migration(5, "Add account emails")]
public sealed class M0005_AddAccountEmails : SchemaMigration
{
    public override void Up()
    {
        Alter.Table("Invites").AddColumn("Email").AsString(256).Nullable();

        var sentAt = Alter.Table("AspNetUsers").AddColumn("PasswordResetSentAt");
        (IsPostgres ? sentAt.AsDateTimeOffset() : sentAt.AsString()).Nullable();
    }

    public override void Down()
    {
        Delete.Column("PasswordResetSentAt").FromTable("AspNetUsers");
        Delete.Column("Email").FromTable("Invites");
    }
}
