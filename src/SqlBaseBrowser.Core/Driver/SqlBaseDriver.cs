using System;
using System.Data.Common;
using System.Reflection;

namespace SqlBaseBrowser.Core.Driver;

/// <summary>Zur Laufzeit geladener Gupta-SQLBase-ADO.NET-Treiber.</summary>
public sealed class SqlBaseDriver
{
    public const string ConnectionTypeName = "Gupta.SQLBase.Data.SQLBaseConnection";
    public const string BuilderTypeName = "Gupta.SQLBase.Data.SQLBaseConnectionStringBuilder";

    private readonly Type connectionType;
    private readonly Type builderType;

    internal SqlBaseDriver(Type connectionType, Type builderType, string source, string version)
    {
        if (!typeof(DbConnection).IsAssignableFrom(connectionType))
            throw new InvalidOperationException($"{connectionType.FullName} ist keine ADO.NET-DbConnection.");

        this.connectionType = connectionType;
        this.builderType = builderType;
        Source = source;
        Version = version;
    }

    /// <summary>Pfad der geladenen Treiber-Assembly.</summary>
    public string Source { get; }

    /// <summary>Assembly-Version des Treibers.</summary>
    public string Version { get; }

    /// <summary>Lädt den Treiber aus der angegebenen Datei.</summary>
    public static SqlBaseDriver Load(string assemblyPath)
    {
        var assembly = Assembly.LoadFrom(assemblyPath);
        return new SqlBaseDriver(
            RequireType(assembly, ConnectionTypeName),
            RequireType(assembly, BuilderTypeName),
            assemblyPath,
            assembly.GetName().Version?.ToString() ?? "?");
    }

    public string BuildConnectionString(ConnectionSettings settings) =>
        ConnectionStringReflector.Build(builderType, settings);

    public IDbConnectionFactory CreateFactory(ConnectionSettings settings) =>
        new ReflectionConnectionFactory(connectionType, BuildConnectionString(settings));

    private static Type RequireType(Assembly assembly, string name) =>
        assembly.GetType(name, throwOnError: false)
        ?? throw new InvalidOperationException($"Typ '{name}' fehlt in {assembly.Location}. Ist das der richtige Treiber?");

    private sealed class ReflectionConnectionFactory : IDbConnectionFactory
    {
        private readonly Type connectionType;
        private readonly string connectionString;

        public ReflectionConnectionFactory(Type connectionType, string connectionString)
        {
            this.connectionType = connectionType;
            this.connectionString = connectionString;
        }

        public DbConnection CreateConnection()
        {
            var connection = (DbConnection)Activator.CreateInstance(connectionType)!;
            connection.ConnectionString = connectionString;
            return connection;
        }
    }
}
