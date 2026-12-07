using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;

namespace SqlBaseBrowser.Core.Data;

/// <summary>Führt SQL gegen eine Verbindung aus. Jeder Aufruf öffnet eine eigene, kurzlebige Verbindung.</summary>
public sealed class QueryExecutor
{
    private readonly IDbConnectionFactory connectionFactory;

    public QueryExecutor(IDbConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    /// <summary>
    /// Führt eine Abfrage aus und liest höchstens <paramref name="maxRows"/> Zeilen.
    /// Alle Spalten sind vom Typ <see cref="object"/>, damit unerwartete Provider-Typen nie scheitern;
    /// Binärwerte werden als Hex-String (<c>0x…</c>) dargestellt.
    /// </summary>
    public QueryResult Query(string sql, int maxRows)
    {
        if (maxRows < 1)
            throw new ArgumentOutOfRangeException(nameof(maxRows), maxRows, "Mindestens eine Zeile.");

        using var connection = connectionFactory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();

        var table = new DataTable { Locale = System.Globalization.CultureInfo.InvariantCulture };
        var fieldCount = reader.FieldCount;
        foreach (var name in UniqueColumnNames(reader, fieldCount))
            table.Columns.Add(name, typeof(object));

        var values = new object[fieldCount];
        var truncated = false;
        table.BeginLoadData();
        while (reader.Read())
        {
            if (table.Rows.Count >= maxRows)
            {
                truncated = true;
                break;
            }

            for (var i = 0; i < fieldCount; i++)
                values[i] = Normalize(reader.GetValue(i));

            table.Rows.Add(values);
        }

        table.EndLoadData();
        return new QueryResult(table, truncated);
    }

    /// <summary>Führt eine Anweisung ohne Ergebnismenge aus und liefert die Anzahl betroffener Zeilen.</summary>
    public int Execute(string sql)
    {
        using var connection = connectionFactory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    internal static object Normalize(object? value) => value switch
    {
        null => DBNull.Value,
        byte[] bytes => "0x" + BitConverter.ToString(bytes).Replace("-", ""),
        _ => value,
    };

    private static List<string> UniqueColumnNames(DbDataReader record, int fieldCount)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>(fieldCount);
        for (var i = 0; i < fieldCount; i++)
        {
            var name = record.GetName(i);
            if (string.IsNullOrEmpty(name))
                name = "Spalte" + (i + 1);

            var unique = name;
            for (var suffix = 2; !seen.Add(unique); suffix++)
                unique = name + "_" + suffix;

            names.Add(unique);
        }

        return names;
    }
}
