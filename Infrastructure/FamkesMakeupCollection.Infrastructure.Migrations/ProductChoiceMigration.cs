using System.Data;

namespace FamkesMakeupCollection.Infrastructure.Migrations;

/// <summary>
/// A migration that adds something the owners of collections manage, and of which each product can have one (see
/// CollectionChoice in Infrastructure.EFC).
/// </summary>
public abstract class ProductChoiceMigration : SchemaMigration
{
    /// <summary>Creates the table, with the same names to start with for every collection there is.</summary>
    protected void CreateChoiceTable(string table, IEnumerable<string> names)
    {
        IdColumn(Create.Table(table), table)
            .WithColumn("Key").Apply(AsUuid).NotNullable()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("MakeupCollectionId").AsInt32().NotNullable()
                .ForeignKey($"FK_{table}_MakeupCollections_MakeupCollectionId", "MakeupCollections", "Id").OnDelete(Rule.Cascade);

        Create.Index($"IX_{table}_Key").OnTable(table).OnColumn("Key").Unique();
        Create.Index($"IX_{table}_MakeupCollectionId_Name").OnTable(table)
            .OnColumn("MakeupCollectionId").Ascending()
            .OnColumn("Name").Ascending()
            .WithOptions().Unique();

        foreach (var name in names)
            Execute.Sql($"""
                INSERT INTO "{table}" ("Key", "Name", "MakeupCollectionId")
                SELECT {NewKey}, '{name}', c."Id" FROM "MakeupCollections" c
                """);
    }

    /// <summary>Lets products refer to one of the table. Deleting that one keeps the products.</summary>
    protected void AddProductColumn(string column, string table)
    {
        // Not with FluentMigrator: it can't add a foreign key to a table that exists on SQLite.
        Execute.Sql($"""
            ALTER TABLE "Products" ADD COLUMN "{column}" INTEGER NULL
                CONSTRAINT "FK_Products_{table}_{column}" REFERENCES "{table}" ("Id") ON DELETE SET NULL
            """);
        Create.Index($"IX_Products_{column}").OnTable("Products").OnColumn(column);
    }

    protected void DeleteProductColumn(string column)
    {
        Delete.Index($"IX_Products_{column}").OnTable("Products");
        Execute.Sql($"""ALTER TABLE "Products" DROP COLUMN "{column}" """);
    }
}
