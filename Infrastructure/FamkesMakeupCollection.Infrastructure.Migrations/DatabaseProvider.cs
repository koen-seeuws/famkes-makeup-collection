namespace FamkesMakeupCollection.Infrastructure.Migrations;

/// <summary>The databases the app runs on: SQLite while developing, PostgreSQL in production.</summary>
public enum DatabaseProvider
{
    Sqlite,
    Postgres
}
