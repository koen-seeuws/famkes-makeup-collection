using System.Data;
using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>Which email addresses accounts had before, to put them back when somebody else changed them.</summary>
[Migration(8, "Add previous emails")]
public sealed class M0008_AddPreviousEmails : SchemaMigration
{
    public override void Up()
    {
        Create.Table("PreviousEmails")
            .WithColumn("TokenHash").AsString(64).NotNullable().PrimaryKey("PK_PreviousEmails")
            .WithColumn("UserId").AsString().NotNullable()
                .ForeignKey("FK_PreviousEmails_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade)
            .WithColumn("Email").AsString(256).NotNullable()
            .WithColumn("ReplacedAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("ExpiresAt").Apply(AsTimestamp).NotNullable();

        Create.Index("IX_PreviousEmails_UserId").OnTable("PreviousEmails").OnColumn("UserId");
    }

    public override void Down() => Delete.Table("PreviousEmails");
}
