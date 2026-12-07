using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SqlBaseBrowser.Core.Settings;

/// <summary>
/// Speichert die zuletzt verwendeten Einstellungen als einfache <c>Schlüssel=Wert</c>-Datei
/// (Standard: <c>%APPDATA%\SqlBaseBrowser\settings.ini</c>). Umgebungsvariablen
/// <c>SQLBASE_*</c> überschreiben gespeicherte Werte; nur dort darf ein Passwort stehen.
/// </summary>
public sealed class SettingsStore
{
    public const string EnvHost = "SQLBASE_HOST";
    public const string EnvPort = "SQLBASE_PORT";
    public const string EnvDatabase = "SQLBASE_DATABASE";
    public const string EnvUser = "SQLBASE_USER";
    public const string EnvPassword = "SQLBASE_PASSWORD";
    public const string EnvDriver = "SQLBASE_DRIVER";

    private readonly string filePath;

    public SettingsStore(string filePath)
    {
        this.filePath = filePath;
    }

    public string FilePath => filePath;

    public static SettingsStore CreateDefault() =>
        new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SqlBaseBrowser",
            "settings.ini"));

    /// <summary>Lädt die Datei; fehlt sie, gibt es Standardwerte.</summary>
    public AppSettings Load()
    {
        if (!File.Exists(filePath))
            return new AppSettings();

        var values = Parse(File.ReadAllLines(filePath, Encoding.UTF8));
        var defaults = new AppSettings();
        return new AppSettings
        {
            Connection = new ConnectionSettings
            {
                Host = Get(values, "Host") ?? "",
                Port = ParsePositive(Get(values, "Port")) ?? ConnectionSettings.DefaultPort,
                Database = Get(values, "Database") ?? "",
                User = Get(values, "User") ?? "",
            },
            DriverPath = Get(values, "DriverPath"),
            MaxRows = ParsePositive(Get(values, "MaxRows")) ?? defaults.MaxRows,
        };
    }

    /// <summary>Speichert alles außer dem Passwort.</summary>
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        string[] lines =
        [
            "# SQLBase Browser – zuletzt verwendete Einstellungen (ohne Passwort)",
            "Host=" + settings.Connection.Host,
            "Port=" + settings.Connection.Port.ToString(CultureInfo.InvariantCulture),
            "Database=" + settings.Connection.Database,
            "User=" + settings.Connection.User,
            "DriverPath=" + (settings.DriverPath ?? ""),
            "MaxRows=" + settings.MaxRows.ToString(CultureInfo.InvariantCulture),
        ];
        File.WriteAllLines(filePath, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>Überschreibt Werte mit gesetzten <c>SQLBASE_*</c>-Umgebungsvariablen.</summary>
    public static AppSettings ApplyEnvironment(AppSettings settings, Func<string, string?> getVariable)
    {
        string? Env(string name)
        {
            var value = getVariable(name);
            return string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
        }

        var connection = settings.Connection;
        return settings with
        {
            Connection = connection with
            {
                Host = Env(EnvHost) ?? connection.Host,
                Port = ParsePositive(Env(EnvPort)) ?? connection.Port,
                Database = Env(EnvDatabase) ?? connection.Database,
                User = Env(EnvUser) ?? connection.User,
                Password = Env(EnvPassword) ?? connection.Password,
            },
            DriverPath = Env(EnvDriver) ?? settings.DriverPath,
        };
    }

    internal static Dictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var entries =
            from raw in lines
            let line = raw.Trim()
            where line.Length > 0 && line[0] is not ('#' or ';')
            let separator = line.IndexOf('=')
            where separator > 0
            select (Key: line.Substring(0, separator).Trim(), Value: line.Substring(separator + 1).Trim());

        // Spätere Einträge überschreiben frühere (wie bisher).
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in entries)
            values[key] = value;

        return values;
    }

    private static string? Get(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && value.Length > 0 ? value : null;

    private static int? ParsePositive(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : null;
}
