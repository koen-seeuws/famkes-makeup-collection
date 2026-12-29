using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// When products and tools were added. Nobody knows for the ones there are, so it stays empty for those; their ids still
/// tell in which order they were added.
/// </summary>
[Migration(12, "Add when items were added")]
public sealed class M0012_AddAddedAt : SchemaMigration
{
    private static readonly string[] Tables = ["Products", "Tools"];

    public override void Up()
    {
        foreach (var table in Tables)
        {
            var addedAt = Alter.Table(table).AddColumn("AddedAt");
            (IsPostgres ? addedAt.AsDateTimeOffset() : addedAt.AsString()).Nullable();
        }
    }

    public override void Down()
    {
        foreach (var table in Tables)
            Delete.Column("AddedAt").FromTable(table);
    }
}
