using FluentMigrator.Runner;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Infrastructure.Migrations;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// The FluentMigrator migrations against the schema EF Core expects (on SQLite): a change to the EF Core model that
/// isn't matched by a migration makes these fail.
/// </summary>
public sealed class DatabaseMigrationTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("famkes-migrations-").FullName;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Migrations_create_the_schema_entity_framework_expects()
    {
        var expected = ConnectionString("ef.db");
        CreateWithEntityFramework(expected);
        var migrated = ConnectionString("migrated.db");

        DatabaseMigrator.MigrateUp(migrated, DatabaseProvider.Sqlite);

        DescribeSchema(migrated).Should().NotBeEmpty().And.Equal(DescribeSchema(expected));
    }

    [Fact]
    public void Migrating_twice_changes_nothing()
    {
        var database = ConnectionString("twice.db");
        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);
        var once = DescribeSchema(database);
        var versions = AppliedVersions(database);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        DescribeSchema(database).Should().Equal(once);
        AppliedVersions(database).Should().NotBeEmpty().And.Equal(versions);
    }

    [Fact]
    public void Somebody_can_save_while_somebody_else_is_reading()
    {
        var database = ConnectionString("overlap.db");
        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        using var reading = new SqliteConnection(database);
        reading.Open();
        using var read = reading.CreateCommand();
        read.CommandText = "SELECT \"Version\" FROM \"VersionInfo\"";
        using var reader = read.ExecuteReader();
        reader.Read();

        using var saving = new SqliteConnection(database);
        saving.Open();
        using var save = saving.CreateCommand();
        save.CommandTimeout = 1;
        save.CommandText = "DELETE FROM \"VersionInfo\"";

        save.Invoking(c => c.ExecuteNonQuery()).Should().NotThrow("the write-ahead log is on");
    }

    [Fact]
    public void Migrations_can_be_undone()
    {
        var database = ConnectionString("undone.db");
        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        Migrate(database, runner => runner.MigrateDown(0));

        DescribeSchema(database).Should().BeEmpty();
        AppliedVersions(database).Should().BeEmpty();
    }

    [Fact]
    public async Task Names_in_the_list_of_a_product_become_labels_of_its_collection_and_the_other_way_around()
    {
        var database = ConnectionString("labels.db");
        Migrate(database, runner => runner.MigrateUp(3));
        Execute(database, """
            INSERT INTO "MakeupCollections" ("Id", "Owner") VALUES (1, 'ALICE'), (2, 'BOB');
            INSERT INTO "Products" ("Id", "Key", "Name", "Brand", "Category", "Quantity", "Status", "MakeupCollectionId", "Labels") VALUES
                (1, '11111111-1111-1111-1111-111111111111', 'Lipstick', 'Bloom', 'Lips', 1, 'Owned', 1, '["Vegan","Crème \"rose\""]'),
                (2, '22222222-2222-2222-2222-222222222222', 'Mascara', 'Bloom', 'Eyes', 1, 'Owned', 1, '["vegan"]'),
                (3, '33333333-3333-3333-3333-333333333333', 'Blush', 'Bloom', 'Cheeks', 1, 'Owned', 1, '[]'),
                (4, '44444444-4444-4444-4444-444444444444', 'Primer', 'Bloom', 'Face', 1, 'Owned', 2, '["Vegan"]');
            """);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        var options = new DbContextOptionsBuilder<MakeupCollectionDbContext>().UseSqlite(database).Options;
        await using (var dbContext = new MakeupCollectionDbContext(options))
        {
            var products = await dbContext.Products.Include(p => p.Labels).OrderBy(p => p.Id).ToListAsync();
            products.Select(p => p.Labels.Select(l => l.Name).Order(StringComparer.Ordinal)).Should()
                .BeEquivalentTo(new string[][] { ["Crème \"rose\"", "Vegan"], ["Vegan"], [], ["Vegan"] }, o => o.WithStrictOrdering());
            products[1].Labels.Should().BeSubsetOf(products[0].Labels);
            products[3].Labels.Should().NotIntersectWith(products[0].Labels, "everybody has labels of their own");

            // The keys are written the way Entity Framework looks for them.
            var key = products[1].Labels.Single().Key;
            (await dbContext.Labels.CountAsync(l => l.Key == key)).Should().Be(1);
            (await dbContext.Labels.CountAsync()).Should().Be(3);
        }

        Migrate(database, runner => runner.MigrateDown(3));

        Texts(database, """SELECT (SELECT group_concat(value, '|') FROM (SELECT value FROM json_each(p."Labels") ORDER BY value)) FROM "Products" p ORDER BY "Id" """)
            .Should().Equal("Crème \"rose\"|Vegan", "Vegan", null, "Vegan");
    }

    [Fact]
    public async Task The_fixed_finish_of_a_product_becomes_one_of_its_collection_and_the_other_way_around()
    {
        var database = ConnectionString("finishes.db");
        Migrate(database, runner => runner.MigrateUp(8));
        string[] fixedFinishes = ["Matte", "Satin", "Natural", "Dewy", "Glossy", "Shimmer", "Metallic", "Glitter"];
        Execute(database, """INSERT INTO "MakeupCollections" ("Id", "Owner") VALUES (1, 'ALICE'), (2, 'BOB'), (3, 'CAROL')""");
        // Everybody but Carol has a product with every finish, and one without.
        foreach (var (collection, finish) in from collection in new[] { 1, 2 } from finish in fixedFinishes.Append(null) select (collection, finish))
            Execute(database, $"""
                INSERT INTO "Products" ("Key", "Name", "Brand", "Category", "Quantity", "Status", "MakeupCollectionId", "Finish")
                VALUES ('{Guid.NewGuid().ToString().ToUpperInvariant()}', '{finish ?? "None"}', 'Bloom', 'Lips', 1, 'Owned', {collection}, {(finish is null ? "NULL" : $"'{finish}'")})
                """);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        var options = new DbContextOptionsBuilder<MakeupCollectionDbContext>().UseSqlite(database).Options;
        await using (var dbContext = new MakeupCollectionDbContext(options))
        {
            var collections = await dbContext.MakeupCollections.Include(c => c.Finishes).ToListAsync();
            collections.Should().HaveCount(3).And.AllSatisfy(c => c.Finishes.Select(f => f.Name).Should().BeEquivalentTo(Core.Domain.CollectionFinish.StarterNames));

            var products = await dbContext.Products.Include(p => p.Finish).ToListAsync();
            products.Should().HaveCount(18).And.AllSatisfy(p => (p.Finish?.Name ?? "None").Should().Be(p.Name))
                .And.AllSatisfy(p => (p.Finish?.MakeupCollectionId ?? p.MakeupCollectionId).Should().Be(p.MakeupCollectionId));

            // The keys are written the way Entity Framework looks for them.
            var key = collections[0].Finishes[0].Key;
            (await dbContext.Finishes.CountAsync(f => f.Key == key)).Should().Be(1);
        }

        Execute(database, """UPDATE "Products" SET "FinishId" = (SELECT "Id" FROM "Finishes" WHERE "Name" = 'Velvet') WHERE "Name" = 'Glitter'""");
        Migrate(database, runner => runner.MigrateDown(8));

        Texts(database, """SELECT "Finish" FROM "Products" WHERE "MakeupCollectionId" = 1 ORDER BY "Id" """)
            .Should().Equal([.. fixedFinishes[..^1], null, null], "there was no velvet finish");
    }

    [Fact]
    public async Task Every_collection_there_is_gets_the_common_colour_families()
    {
        var database = ConnectionString("colour-families.db");
        Migrate(database, runner => runner.MigrateUp(8));
        Execute(database, """
            INSERT INTO "MakeupCollections" ("Id", "Owner") VALUES (1, 'ALICE'), (2, 'BOB');
            INSERT INTO "Products" ("Id", "Key", "Name", "Brand", "Category", "Quantity", "Status", "MakeupCollectionId") VALUES
                (1, '11111111-1111-1111-1111-111111111111', 'Red Lipstick', 'Bloom', 'Lips', 1, 'Owned', 1);
            """);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        var options = new DbContextOptionsBuilder<MakeupCollectionDbContext>().UseSqlite(database).Options;
        await using var dbContext = new MakeupCollectionDbContext(options);
        var collections = await dbContext.MakeupCollections.Include(c => c.ColourFamilies).ToListAsync();
        collections.Should().HaveCount(2)
            .And.AllSatisfy(c => c.ColourFamilies.Select(f => f.Name).Should().BeEquivalentTo(Core.Domain.ColourFamily.StarterNames));
        (await dbContext.Products.SingleAsync()).ColourFamilyId.Should().BeNull("its name doesn't tell for sure");

        // The keys are written the way Entity Framework looks for them.
        var key = collections[0].ColourFamilies[0].Key;
        (await dbContext.ColourFamilies.CountAsync(f => f.Key == key)).Should().Be(1);
    }

    [Fact]
    public void What_was_paid_stays_when_the_retail_price_is_added_and_removed()
    {
        var database = ConnectionString("retail-price.db");
        Migrate(database, runner => runner.MigrateUp(8));
        Execute(database, """
            INSERT INTO "MakeupCollections" ("Id", "Owner") VALUES (1, 'ALICE');
            INSERT INTO "Products" ("Key", "Name", "Brand", "Category", "Quantity", "Status", "MakeupCollectionId", "PurchasePrice")
                VALUES ('11111111-1111-1111-1111-111111111111', 'Lipstick', 'Bloom', 'Lips', 1, 'Owned', 1, '15.0');
            """);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);
        Texts(database, """SELECT "RetailPrice" FROM "Products" """).Should().Equal([null], "it is not known");
        Migrate(database, runner => runner.MigrateDown(8));

        Texts(database, """SELECT "PurchasePrice" FROM "Products" """).Should().Equal("15.0");
    }

    [Fact]
    public void When_the_items_there_are_were_added_is_not_known()
    {
        var database = ConnectionString("added-at.db");
        Migrate(database, runner => runner.MigrateUp(11));
        var before = DescribeSchema(database);
        Execute(database, """
            INSERT INTO "MakeupCollections" ("Id", "Owner") VALUES (1, 'ALICE');
            INSERT INTO "Products" ("Key", "Name", "Brand", "Category", "Quantity", "Status", "MakeupCollectionId")
                VALUES ('11111111-1111-1111-1111-111111111111', 'Lipstick', 'Bloom', 'Lips', 1, 'Owned', 1);
            INSERT INTO "Tools" ("Key", "Name", "Type", "Quantity", "Condition", "Status", "MakeupCollectionId")
                VALUES ('22222222-2222-2222-2222-222222222222', 'Fan brush', 'Brush', 1, 'Good', 'Owned', 1);
            """);

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);
        Texts(database, """SELECT "AddedAt" FROM "Products" UNION ALL SELECT "AddedAt" FROM "Tools" """).Should().Equal(null, null);
        Migrate(database, runner => runner.MigrateDown(11));

        DescribeSchema(database).Should().Equal(before);
        Texts(database, """SELECT "Name" FROM "Products" UNION ALL SELECT "Name" FROM "Tools" """).Should().Equal("Lipstick", "Fan brush");
    }

    private static void Migrate(string connectionString, Action<IMigrationRunner> migrate)
    {
        using var services = new ServiceCollection().AddFluentMigratorCore()
            .ConfigureRunner(runner => runner.AddSQLite().WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(DatabaseMigrator).Assembly).For.Migrations())
            .BuildServiceProvider();
        migrate(services.GetRequiredService<IMigrationRunner>());
    }

    private static void Execute(string connectionString, string sql)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static List<string?> Texts(string connectionString, string sql)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();

        var texts = new List<string?>();
        while (reader.Read())
            texts.Add(reader.IsDBNull(0) ? null : reader.GetString(0));
        return texts;
    }

    private string ConnectionString(string fileName) => $"Data Source={Path.Combine(_directory, fileName)}";

    /// <summary>The tables as Entity Framework would create them itself.</summary>
    private static void CreateWithEntityFramework(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<MakeupCollectionDbContext>(options => options.UseSqlite(connectionString));
        services.AddAccountServices(options => options.UseSqlite(connectionString));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // The collection tables first: EnsureCreated does nothing once the database has any table.
        scope.ServiceProvider.GetRequiredService<MakeupCollectionDbContext>().Database.EnsureCreated();
        scope.ServiceProvider.GetRequiredService<AccountsDbContext>()
            .GetService<IRelationalDatabaseCreator>().CreateTables();
    }

    /// <summary>Every table's columns, keys, indexes and foreign keys, one line each (FluentMigrator's VersionInfo left out).</summary>
    private static List<string> DescribeSchema(string connectionString)
    {
        const string sql = """
            SELECT 'table ' || m.name || ' autoincrement=' || (m.sql LIKE '%AUTOINCREMENT%')
            FROM sqlite_master m WHERE m.type = 'table'
            UNION ALL
            SELECT 'column ' || m.name || '.' || c.name || ' ' || c.type || ' notnull=' || c."notnull" || ' pk=' || c.pk
            FROM sqlite_master m, pragma_table_info(m.name) c WHERE m.type = 'table'
            UNION ALL
            SELECT 'index ' || m.name || '.' || i.name || ' unique=' || i."unique" || ' on '
                   || (SELECT group_concat(ii.name, ',') FROM pragma_index_info(i.name) ii)
            FROM sqlite_master m, pragma_index_list(m.name) i WHERE m.type = 'table' AND i.origin = 'c'
            UNION ALL
            SELECT 'foreign key ' || m.name || '.' || f."from" || ' -> ' || f."table" || '.' || f."to" || ' on delete ' || f.on_delete
            FROM sqlite_master m, pragma_foreign_key_list(m.name) f WHERE m.type = 'table'
            """;

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();

        var lines = new List<string>();
        while (reader.Read())
            lines.Add(reader.GetString(0));

        return lines
            .Where(line => !line.Contains("VersionInfo") && !line.Contains("sqlite_sequence"))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static List<long> AppliedVersions(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Version" FROM "VersionInfo" ORDER BY "Version" """;
        using var reader = command.ExecuteReader();

        var versions = new List<long>();
        while (reader.Read())
            versions.Add(reader.GetInt64(0));
        return versions;
    }
}
