using System.Data;

namespace SqlBaseBrowser.Core.Data;

/// <summary>Ergebnis einer Abfrage. <see cref="Truncated"/> ist gesetzt, wenn bei der Zeilengrenze abgebrochen wurde.</summary>
public sealed record QueryResult(DataTable Table, bool Truncated);
