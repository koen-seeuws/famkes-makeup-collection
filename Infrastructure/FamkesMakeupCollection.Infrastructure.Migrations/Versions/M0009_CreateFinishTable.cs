using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// The finishes of a collection (see Finish in Infrastructure.EFC). Before, every product had one of eight fixed names:
/// every collection gets those, and some more, and its products keep the finish they had.
/// </summary>
[Migration(9, "Create the finish table")]
public sealed class M0009_CreateFinishTable : ProductChoiceMigration
{
    /// <summary>The ones products could already have.</summary>
    private static readonly string[] FixedFinishes = ["Matte", "Satin", "Natural", "Dewy", "Glossy", "Shimmer", "Metallic", "Glitter"];

    private static readonly string[] MoreFinishes =
        ["Soft matte", "Velvet", "Cream", "Sheer", "Radiant", "Pearl", "Duochrome", "Holographic"];

    public override void Up()
    {
        CreateChoiceTable("Finishes", [.. FixedFinishes, .. MoreFinishes]);
        AddProductColumn("FinishId", "Finishes");

        Execute.Sql("""
            UPDATE "Products" SET "FinishId" = (
                SELECT f."Id" FROM "Finishes" f
                WHERE f."MakeupCollectionId" = "Products"."MakeupCollectionId" AND f."Name" = "Products"."Finish")
            WHERE "Finish" IS NOT NULL
            """);
        Execute.Sql("""ALTER TABLE "Products" DROP COLUMN "Finish" """);
    }

    /// <summary>Products with another finish than the fixed ones lose it.</summary>
    public override void Down()
    {
        Execute.Sql($"""ALTER TABLE "Products" ADD COLUMN "Finish" {(IsPostgres ? "character varying(20)" : "TEXT")} NULL""");
        Execute.Sql($"""
            UPDATE "Products" SET "Finish" = (
                SELECT f."Name" FROM "Finishes" f
                WHERE f."Id" = "Products"."FinishId" AND f."Name" IN ({string.Join(", ", FixedFinishes.Select(name => $"'{name}'"))}))
            """);

        DeleteProductColumn("FinishId");
        Delete.Table("Finishes");
    }
}
