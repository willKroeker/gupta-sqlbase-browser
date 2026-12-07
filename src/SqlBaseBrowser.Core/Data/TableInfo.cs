namespace SqlBaseBrowser.Core.Data;

/// <summary>Eintrag aus dem Systemkatalog <c>SYSADM.SYSTABLES</c>.</summary>
public sealed record TableInfo
{
    public string Creator { get; init; } = "";

    public string Name { get; init; } = "";

    /// <summary>T = Tabelle, V = View.</summary>
    public string Type { get; init; } = "";

    public bool IsSystem { get; init; }

    /// <summary>Geschätzte Zeilenzahl aus der Katalogstatistik (kann veraltet sein).</summary>
    public string RowCount { get; init; } = "";

    public bool IsView => Type == "V";

    public string DisplayName => Creator + "." + Name;

    public string QualifiedName => SqlText.QuoteIdentifier(Creator) + "." + SqlText.QuoteIdentifier(Name);
}
