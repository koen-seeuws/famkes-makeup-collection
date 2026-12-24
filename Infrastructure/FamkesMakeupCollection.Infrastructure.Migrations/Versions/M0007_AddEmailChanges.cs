using System.Data;
using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>Who wants another email address for their account, but still has to confirm it.</summary>
[Migration(7, "Add email changes")]
public sealed class M0007_AddEmailChanges : SchemaMigration
{
    public override void Up()
    {
        Create.Table("EmailChanges")
            .WithColumn("UserId").AsString().NotNullable().PrimaryKey("PK_EmailChanges")
                .ForeignKey("FK_EmailChanges_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade)
            .WithColumn("TokenHash").AsString(64).NotNullable()
            .WithColumn("Email").AsString(256).NotNullable()
            .WithColumn("CreatedAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("ExpiresAt").Apply(AsTimestamp).NotNullable();

        Create.Index("IX_EmailChanges_TokenHash").OnTable("EmailChanges").OnColumn("TokenHash").Unique();
    }

    public override void Down() => Delete.Table("EmailChanges");
}
