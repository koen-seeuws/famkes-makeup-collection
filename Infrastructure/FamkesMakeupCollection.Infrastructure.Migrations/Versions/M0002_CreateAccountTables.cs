using System.Data;
using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// The ASP.NET Core Identity tables (schema version 1), the invites and the data protection keys
/// (see AccountsDbContext in Infrastructure.Identity).
/// </summary>
[Migration(2, "Create the account tables")]
public sealed class M0002_CreateAccountTables : SchemaMigration
{
    public override void Up()
    {
        Create.Table("AspNetUsers")
            .WithColumn("Id").AsString().NotNullable().PrimaryKey("PK_AspNetUsers")
            .WithColumn("FirstName").AsString(100).NotNullable()
            .WithColumn("LastName").AsString(100).NotNullable()
            .WithColumn("CreatedAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("UserName").AsString(256).Nullable()
            .WithColumn("NormalizedUserName").AsString(256).Nullable()
            .WithColumn("Email").AsString(256).Nullable()
            .WithColumn("NormalizedEmail").AsString(256).Nullable()
            .WithColumn("EmailConfirmed").AsBoolean().NotNullable()
            .WithColumn("PasswordHash").AsString().Nullable()
            .WithColumn("SecurityStamp").AsString().Nullable()
            .WithColumn("ConcurrencyStamp").AsString().Nullable()
            .WithColumn("PhoneNumber").AsString().Nullable()
            .WithColumn("PhoneNumberConfirmed").AsBoolean().NotNullable()
            .WithColumn("TwoFactorEnabled").AsBoolean().NotNullable()
            .WithColumn("LockoutEnd").Apply(AsTimestamp).Nullable()
            .WithColumn("LockoutEnabled").AsBoolean().NotNullable()
            .WithColumn("AccessFailedCount").AsInt32().NotNullable();

        Create.Table("AspNetRoles")
            .WithColumn("Id").AsString().NotNullable().PrimaryKey("PK_AspNetRoles")
            .WithColumn("Name").AsString(256).Nullable()
            .WithColumn("NormalizedName").AsString(256).Nullable()
            .WithColumn("ConcurrencyStamp").AsString().Nullable();

        IdColumn(Create.Table("AspNetRoleClaims"), "AspNetRoleClaims")
            .WithColumn("RoleId").AsString().NotNullable()
                .ForeignKey("FK_AspNetRoleClaims_AspNetRoles_RoleId", "AspNetRoles", "Id").OnDelete(Rule.Cascade)
            .WithColumn("ClaimType").AsString().Nullable()
            .WithColumn("ClaimValue").AsString().Nullable();

        IdColumn(Create.Table("AspNetUserClaims"), "AspNetUserClaims")
            .WithColumn("UserId").AsString().NotNullable()
                .ForeignKey("FK_AspNetUserClaims_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade)
            .WithColumn("ClaimType").AsString().Nullable()
            .WithColumn("ClaimValue").AsString().Nullable();

        Create.Table("AspNetUserLogins")
            .WithColumn("LoginProvider").AsString().NotNullable().PrimaryKey("PK_AspNetUserLogins")
            .WithColumn("ProviderKey").AsString().NotNullable().PrimaryKey("PK_AspNetUserLogins")
            .WithColumn("ProviderDisplayName").AsString().Nullable()
            .WithColumn("UserId").AsString().NotNullable()
                .ForeignKey("FK_AspNetUserLogins_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade);

        Create.Table("AspNetUserRoles")
            .WithColumn("UserId").AsString().NotNullable().PrimaryKey("PK_AspNetUserRoles")
                .ForeignKey("FK_AspNetUserRoles_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade)
            .WithColumn("RoleId").AsString().NotNullable().PrimaryKey("PK_AspNetUserRoles")
                .ForeignKey("FK_AspNetUserRoles_AspNetRoles_RoleId", "AspNetRoles", "Id").OnDelete(Rule.Cascade);

        Create.Table("AspNetUserTokens")
            .WithColumn("UserId").AsString().NotNullable().PrimaryKey("PK_AspNetUserTokens")
                .ForeignKey("FK_AspNetUserTokens_AspNetUsers_UserId", "AspNetUsers", "Id").OnDelete(Rule.Cascade)
            .WithColumn("LoginProvider").AsString().NotNullable().PrimaryKey("PK_AspNetUserTokens")
            .WithColumn("Name").AsString().NotNullable().PrimaryKey("PK_AspNetUserTokens")
            .WithColumn("Value").AsString().Nullable();

        IdColumn(Create.Table("Invites"), "Invites")
            .WithColumn("TokenHash").AsString(64).NotNullable()
            .WithColumn("Note").AsString(200).Nullable()
            .WithColumn("GrantsAdmin").AsBoolean().NotNullable()
            .WithColumn("CreatedBy").AsString(256).NotNullable()
            .WithColumn("CreatedAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("ExpiresAt").Apply(AsTimestamp).NotNullable()
            .WithColumn("RevokedAt").Apply(AsTimestamp).Nullable()
            .WithColumn("RedeemedAt").Apply(AsTimestamp).Nullable()
            .WithColumn("RedeemedBy").AsString(256).Nullable();

        // The keys that protect the login cookies, so restarts don't sign everybody out.
        IdColumn(Create.Table("DataProtectionKeys"), "DataProtectionKeys")
            .WithColumn("FriendlyName").AsString().Nullable()
            .WithColumn("Xml").AsString().Nullable();

        Create.Index("UserNameIndex").OnTable("AspNetUsers").OnColumn("NormalizedUserName").Unique();
        Create.Index("EmailIndex").OnTable("AspNetUsers").OnColumn("NormalizedEmail");
        Create.Index("RoleNameIndex").OnTable("AspNetRoles").OnColumn("NormalizedName").Unique();
        Create.Index("IX_AspNetRoleClaims_RoleId").OnTable("AspNetRoleClaims").OnColumn("RoleId");
        Create.Index("IX_AspNetUserClaims_UserId").OnTable("AspNetUserClaims").OnColumn("UserId");
        Create.Index("IX_AspNetUserLogins_UserId").OnTable("AspNetUserLogins").OnColumn("UserId");
        Create.Index("IX_AspNetUserRoles_RoleId").OnTable("AspNetUserRoles").OnColumn("RoleId");
        Create.Index("IX_Invites_TokenHash").OnTable("Invites").OnColumn("TokenHash").Unique();
    }

    public override void Down()
    {
        Delete.Table("DataProtectionKeys");
        Delete.Table("Invites");
        Delete.Table("AspNetUserTokens");
        Delete.Table("AspNetUserRoles");
        Delete.Table("AspNetUserLogins");
        Delete.Table("AspNetUserClaims");
        Delete.Table("AspNetRoleClaims");
        Delete.Table("AspNetRoles");
        Delete.Table("AspNetUsers");
    }
}
