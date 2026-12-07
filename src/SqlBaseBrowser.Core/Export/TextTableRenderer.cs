using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace SqlBaseBrowser.Core.Export;

/// <summary>Rendert eine Tabelle als ausgerichteten Klartext (für die Text-Ansicht und zum Kopieren).</summary>
public static class TextTableRenderer
{
    public const int DefaultMaxColumnWidth = 60;

    public static string Render(DataTable table, int maxColumnWidth = DefaultMaxColumnWidth)
    {
        if (maxColumnWidth < 2)
            throw new ArgumentOutOfRangeException(nameof(maxColumnWidth), maxColumnWidth, "Mindestens 2 Zeichen.");

        var columnCount = table.Columns.Count;
        var header = table.Columns.Cast<DataColumn>()
            .Select(c => c.ColumnName.Length > maxColumnWidth ? c.ColumnName.Substring(0, maxColumnWidth) : c.ColumnName)
            .ToArray();
        List<string[]> rows = [.. table.Rows.Cast<DataRow>().Select(r => r.ItemArray.Select(v => Cell(v, maxColumnWidth)).ToArray())];

        var widths = new int[columnCount];
        for (var i = 0; i < columnCount; i++)
            widths[i] = rows.Aggregate(header[i].Length, (w, r) => Math.Max(w, r[i].Length));

        var sb = new StringBuilder();
        sb.AppendLine(Line(header, widths));
        sb.AppendLine(string.Join("-+-", widths.Select(w => new string('-', w))));
        foreach (var row in rows)
            sb.AppendLine(Line(row, widths));

        return sb.ToString();
    }

    private static string Cell(object? value, int maxWidth)
    {
        var text = value is DBNull ? "NULL" : ValueFormatter.Format(value);
        text = text.Replace("\r\n", " ¶ ").Replace("\n", " ¶ ").Replace("\r", " ¶ ").Replace("\t", " ");
        return text.Length > maxWidth ? text.Substring(0, maxWidth - 1) + "…" : text;
    }

    private static string Line(string[] cells, int[] widths) =>
        string.Join(" | ", cells.Select((c, i) => c.PadRight(widths[i]))).TrimEnd();
}
