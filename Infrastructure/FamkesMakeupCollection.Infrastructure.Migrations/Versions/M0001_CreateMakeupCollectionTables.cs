using System.Data;
using FluentMigrator;
using FluentMigrator.Builders.Create.Table;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// The makeup collections, who they are shared with, and the products and tools in them (see the EF Core configurations
/// in Infrastructure.EFC).
/// </summary>
[Migration(1, "Create the makeup collection tables")]
public sealed class M0001_CreateMakeupCollectionTables : SchemaMigration
{
    public override void Up()
    {
        IdColumn(Create.Table("MakeupCollections"), "MakeupCollections")
            .WithColumn("Owner").AsString(256).NotNullable();

        IdColumn(Create.Table("CollectionMembers"), "CollectionMembers")
            .WithColumn("UserId").AsString(256).NotNullable()
            .WithColumn("Role").AsString(20).NotNullable()
            .WithColumn("MakeupCollectionId").AsInt32().NotNullable()
                .ForeignKey("FK_CollectionMembers_MakeupCollections_MakeupCollectionId", "MakeupCollections", "Id")
                .OnDelete(Rule.Cascade);

        CollectionItemColumns(IdColumn(Create.Table("Products"), "Products"), "Products")
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("Brand").AsString(100).NotNullable()
            .WithColumn("Category").AsString(20).NotNullable()
            .WithColumn("Type").AsString(100).Nullable()
            .WithColumn("Line").AsString(100).Nullable()
            .WithColumn("Shade").AsString(100).Nullable()
            .WithColumn("Finish").AsString(20).Nullable()
            .WithColumn("Edition").AsString(100).Nullable()
            .WithColumn("Size").AsString(100).Nullable()
            .WithColumn("Labels").Apply(AsStringList).NotNullable()
            .WithColumn("Barcode").AsString(14).Nullable()
            .WithColumn("UsageStatus").AsString(20).Nullable()
            .WithColumn("OpenedOn").Apply(AsDay).Nullable()
            .WithColumn("PeriodAfterOpeningMonths").AsInt32().Nullable()
            .WithColumn("ExpiresOn").Apply(AsDay).Nullable();

        CollectionItemColumns(IdColumn(Create.Table("Tools"), "Tools"), "Tools")
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("Type").AsString(20).NotNullable()
            .WithColumn("Brand").AsString(100).Nullable()
            .WithColumn("Model").AsString(100).Nullable()
            .WithColumn("Colour").AsString(100).Nullable()
            .WithColumn("Condition").AsString(20).NotNullable();

        Create.Index("IX_MakeupCollections_Owner").OnTable("MakeupCollections").OnColumn("Owner").Unique();
        Create.Index("IX_CollectionMembers_MakeupCollectionId_UserId").OnTable("CollectionMembers")
            .OnColumn("MakeupCollectionId").Ascending()
            .OnColumn("UserId").Ascending()
            .WithOptions().Unique();
        Create.Index("IX_CollectionMembers_UserId").OnTable("CollectionMembers").OnColumn("UserId");
        foreach (var table in new[] { "Products", "Tools" })
        {
            Create.Index($"IX_{table}_MakeupCollectionId").OnTable(table).OnColumn("MakeupCollectionId");
            Create.Index($"IX_{table}_Key").OnTable(table).OnColumn("Key").Unique();
        }
    }

    public override void Down()
    {
        Delete.Table("Tools");
        Delete.Table("Products");
        Delete.Table("CollectionMembers");
        Delete.Table("MakeupCollections");
    }

    /// <summary>The columns products and tools have in common (see CollectionItem in Infrastructure.EFC).</summary>
    private ICreateTableColumnOptionOrWithColumnSyntax CollectionItemColumns(
        ICreateTableColumnOptionOrWithColumnSyntax table, string tableName) =>
        table
            .WithColumn("Key").Apply(AsUuid).NotNullable()
            .WithColumn("Quantity").AsInt32().NotNullable()
            .WithColumn("Status").AsString(20).NotNullable()
            .WithColumn("PurchaseDate").Apply(AsDay).Nullable()
            .WithColumn("PurchasePrice").Apply(AsMoney).Nullable()
            .WithColumn("PurchaseOrigin").AsString(20).Nullable()
            .WithColumn("Notes").AsString(2000).Nullable()
            .WithColumn("ThumbnailUrl").AsString(500).Nullable()
            .WithColumn("MakeupCollectionId").AsInt32().NotNullable()
                .ForeignKey($"FK_{tableName}_MakeupCollections_MakeupCollectionId", "MakeupCollections", "Id")
                .OnDelete(Rule.Cascade);
}
