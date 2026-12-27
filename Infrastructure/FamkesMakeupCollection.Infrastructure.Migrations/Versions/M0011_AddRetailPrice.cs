using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>What items normally cost in the shop, next to what was paid for them. Not known for the ones there are.</summary>
[Migration(11, "Add the retail price")]
public sealed class M0011_AddRetailPrice : SchemaMigration
{
    private static readonly string[] Tables = ["Products", "Tools"];

    public override void Up()
    {
        // The type of PurchasePrice on each database.
        foreach (var table in Tables)
            Execute.Sql($"""ALTER TABLE "{table}" ADD COLUMN "RetailPrice" {(IsPostgres ? "numeric(10,2)" : "TEXT")} NULL""");
    }

    public override void Down()
    {
        foreach (var table in Tables)
            Execute.Sql($"""ALTER TABLE "{table}" DROP COLUMN "RetailPrice" """);
    }
}
