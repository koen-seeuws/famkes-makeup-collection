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

        DatabaseMigrator.MigrateUp(database, DatabaseProvider.Sqlite);

        DescribeSchema(database).Should().Equal(once);
        AppliedVersions(database).Should().Equal(1L, 2L, 3L);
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

        using (var services = new ServiceCollection().AddFluentMigratorCore()
                   .ConfigureRunner(runner => runner.AddSQLite().WithGlobalConnectionString(database)
                       .ScanIn(typeof(DatabaseMigrator).Assembly).For.Migrations())
                   .BuildServiceProvider())
            services.GetRequiredService<IMigrationRunner>().MigrateDown(0);

        DescribeSchema(database).Should().BeEmpty();
        AppliedVersions(database).Should().BeEmpty();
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
