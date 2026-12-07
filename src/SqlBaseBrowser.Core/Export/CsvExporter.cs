using System.Data;
using System.IO;
using System.Linq;
using System.Text;

namespace SqlBaseBrowser.Core.Export;

/// <summary>CSV-Export: Semikolon-getrennt, alle Felder in Anführungszeichen, UTF-8 mit BOM (Excel-freundlich).</summary>
public static class CsvExporter
{
    public const char Separator = ';';

    public static string ToCsv(DataTable table)
    {
        var sb = new StringBuilder();
        AppendLine(sb, table.Columns.Cast<DataColumn>().Select(c => c.ColumnName));
        foreach (DataRow row in table.Rows)
            AppendLine(sb, row.ItemArray.Select(ValueFormatter.Format));

        return sb.ToString();
    }

    public static void Save(DataTable table, string path) =>
        File.WriteAllText(path, ToCsv(table), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    private static void AppendLine(StringBuilder sb, System.Collections.Generic.IEnumerable<string> fields) =>
        sb.Append(string.Join(Separator.ToString(), fields.Select(Quote))).Append("\r\n");

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
