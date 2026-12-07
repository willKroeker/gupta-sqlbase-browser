using System;
using System.Data.Common;
using Microsoft.Data.Sqlite;

namespace SqlBaseBrowser.Core.Tests;

/// <summary>
/// Echte ADO.NET-Verbindung gegen eine geteilte In-Memory-SQLite-Datenbank. Sie ersetzt in Tests
/// den proprietären SQLBase-Treiber; geprüft wird das treiberunabhängige Verhalten.
/// </summary>
internal sealed class SqliteConnectionFactory : IDbConnectionFactory, IDisposable
{
    private readonly string connectionString = $"Data Source=test-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection keepAlive;

    public SqliteConnectionFactory()
    {
        keepAlive = new SqliteConnection(connectionString);
        keepAlive.Open();
    }

    public DbConnection CreateConnection() => new SqliteConnection(connectionString);

    public void Execute(string sql)
    {
        using var command = keepAlive.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void Dispose() => keepAlive.Dispose();
}
