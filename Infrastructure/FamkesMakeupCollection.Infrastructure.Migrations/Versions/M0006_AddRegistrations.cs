using System.Data;
using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>Who signed up but still has to confirm their email address, and which invites were really emailed.</summary>
[Migration(6, "Add registrations")]
public sealed class M0006_AddRegistrations : SchemaMigration
{
    public override void Up()
    {
        var emailedAt = Alter.Table("Invites").AddColumn("EmailedAt");
        (IsPostgres ? emailedAt.AsDateTimeOffset() : emailedAt.AsString()).Nullable();

        Create.Table("Registrations")
            .WithColumn("InviteId").AsInt32().NotNullable().PrimaryKey("PK_Registrations")
                .ForeignKey("FK_Registrations_Invites_InviteId", "Invites", "Id").OnDelete(Rule.Cascade)
            .WithColumn("TokenHash").AsString(64).NotNullable()
            .WithColumn("FirstName").AsString(100).NotNullable()
            .WithColumn("LastName").AsString(100).NotNullable()
            .WithColumn("Email").AsString(256).NotNullable()
            .WithColumn("PasswordHash").AsString().NotNullable()
            .WithColumn("CreatedAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("ExpiresAt").Apply(AsTimestamp).NotNullable();

        Create.Index("IX_Registrations_TokenHash").OnTable("Registrations").OnColumn("TokenHash").Unique();
    }

    public override void Down()
    {
        Delete.Table("Registrations");
        Delete.Column("EmailedAt").FromTable("Invites");
    }
}
