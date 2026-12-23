using System.Data;
using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// The labels of a collection, and which products have them (see Label in Infrastructure.EFC). Before, every product had a
/// list of names of its own: those become the labels of its collection.
/// </summary>
[Migration(4, "Create the label tables")]
public sealed class M0004_CreateLabelTables : SchemaMigration
{
    /// <summary>One row per name in the list of a product.</summary>
    private string ProductsWithNames => IsPostgres
        ? """ "Products" p CROSS JOIN LATERAL unnest(p."Labels") AS n(value) """
        : """ "Products" p CROSS JOIN json_each(p."Labels") n """;

    /// <summary>A random key, on SQLite in the upper case text that EF Core writes there.</summary>
    private string NewKey => IsPostgres
        ? "gen_random_uuid()"
        : """
          hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2) || '-'
              || substr('89AB', 1 + (random() & 3), 1) || substr(hex(randomblob(2)), 2) || '-' || hex(randomblob(6))
          """;

    public override void Up()
    {
        IdColumn(Create.Table("Labels"), "Labels")
            .WithColumn("Key").Apply(AsUuid).NotNullable()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("MakeupCollectionId").AsInt32().NotNullable()
                .ForeignKey("FK_Labels_MakeupCollections_MakeupCollectionId", "MakeupCollections", "Id").OnDelete(Rule.Cascade);

        Create.Table("ProductLabels")
            .WithColumn("ProductId").AsInt32().NotNullable().PrimaryKey("PK_ProductLabels")
                .ForeignKey("FK_ProductLabels_Products_ProductId", "Products", "Id").OnDelete(Rule.Cascade)
            .WithColumn("LabelId").AsInt32().NotNullable().PrimaryKey("PK_ProductLabels")
                .ForeignKey("FK_ProductLabels_Labels_LabelId", "Labels", "Id").OnDelete(Rule.Cascade);

        Create.Index("IX_Labels_Key").OnTable("Labels").OnColumn("Key").Unique();
        Create.Index("IX_Labels_MakeupCollectionId_Name").OnTable("Labels")
            .OnColumn("MakeupCollectionId").Ascending()
            .OnColumn("Name").Ascending()
            .WithOptions().Unique();
        Create.Index("IX_ProductLabels_LabelId").OnTable("ProductLabels").OnColumn("LabelId");

        // "Vegan" and "vegan" become one label.
        Execute.Sql($"""
            INSERT INTO "Labels" ("Key", "Name", "MakeupCollectionId")
            SELECT {NewKey}, MIN(n.value), p."MakeupCollectionId"
            FROM {ProductsWithNames}
            GROUP BY p."MakeupCollectionId", lower(n.value)
            """);
        Execute.Sql($"""
            INSERT INTO "ProductLabels" ("ProductId", "LabelId")
            SELECT DISTINCT p."Id", l."Id"
            FROM {ProductsWithNames}
            JOIN "Labels" l ON l."MakeupCollectionId" = p."MakeupCollectionId" AND lower(l."Name") = lower(n.value)
            """);

        Execute.Sql("""ALTER TABLE "Products" DROP COLUMN "Labels" """);
    }

    public override void Down()
    {
        Execute.Sql(IsPostgres
            ? """ALTER TABLE "Products" ADD COLUMN "Labels" text[] NOT NULL DEFAULT '{}' """
            : """ALTER TABLE "Products" ADD COLUMN "Labels" TEXT NOT NULL DEFAULT '[]' """);
        Execute.Sql($"""
            UPDATE "Products" SET "Labels" = (
                SELECT {(IsPostgres ? """COALESCE(array_agg(l."Name"::text), '{}')""" : """json_group_array(l."Name")""")}
                FROM "ProductLabels" pl JOIN "Labels" l ON l."Id" = pl."LabelId"
                WHERE pl."ProductId" = "Products"."Id")
            """);

        Delete.Table("ProductLabels");
        Delete.Table("Labels");
    }
}
