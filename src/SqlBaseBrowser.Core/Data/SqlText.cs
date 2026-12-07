using System.Text.RegularExpressions;

namespace SqlBaseBrowser.Core.Data;

/// <summary>Hilfsfunktionen rund um SQL-Text: Schlüsselwort-Erkennung und Quoting.</summary>
public static class SqlText
{
    private static readonly Regex LeadingKeyword = new(
        @"^(\s|--[^\n]*(\n|$)|/\*.*?\*/)*(?<kw>[A-Za-z]+)",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex PlainIdentifier = new(
        "^[A-Za-z_][A-Za-z0-9_]*$",
        RegexOptions.CultureInvariant);

    /// <summary>Erstes Schlüsselwort in Großbuchstaben, führende Kommentare werden übersprungen.</summary>
    public static string FirstKeyword(string? sql)
    {
        var match = LeadingKeyword.Match(sql ?? "");
        return match.Success ? match.Groups["kw"].Value.ToUpperInvariant() : "";
    }

    /// <summary>
    /// <c>true</c> für lesende Anweisungen (SELECT/WITH). Das ist ein Komfort-Schutz gegen
    /// versehentliche Änderungen, keine Sicherheitsgrenze: Rechte gehören in die Datenbank.
    /// </summary>
    public static bool IsReadOnly(string? sql) => FirstKeyword(sql) is "SELECT" or "WITH";

    /// <summary>Entfernt Leerraum und abschließende Semikolons.</summary>
    public static string Normalize(string? sql) => (sql ?? "").Trim().TrimEnd(';').Trim();

    public static string QuoteIdentifier(string identifier) =>
        PlainIdentifier.IsMatch(identifier) ? identifier : "\"" + identifier.Replace("\"", "\"\"") + "\"";

    public static string QuoteLiteral(string value) => "'" + value.Replace("'", "''") + "'";
}
