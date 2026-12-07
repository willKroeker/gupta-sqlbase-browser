using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Xunit;
using SqlBaseBrowser.Core.Export;

namespace SqlBaseBrowser.Core.Tests.Export;

public sealed class ExportTests
{
    private static DataTable Sample()
    {
        var dt = new DataTable();
        dt.Columns.Add("ID", typeof(object));
        dt.Columns.Add("TEXT", typeof(object));
        dt.Columns.Add("BETRAG", typeof(object));
        dt.Rows.Add(1, "Zeile \"eins\"", 1.5m);
        dt.Rows.Add(2, DBNull.Value, DBNull.Value);
        return dt;
    }

    [Fact]
    public void Format_IsCultureInvariant()
    {
        var previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("1234.5", ValueFormatter.Format(1234.5m));
            Assert.Equal("12/07/2026 13:45:00", ValueFormatter.Format(new DateTime(2026, 12, 7, 13, 45, 0)));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("abc", "abc")]
    public void Format_HandlesNullAndStrings(object? value, string expected)
    {
        Assert.Equal(expected, ValueFormatter.Format(value));
        Assert.Equal("", ValueFormatter.Format(DBNull.Value));
    }

    [Fact]
    public void ToCsv_QuotesAllFields_AndEscapesQuotes()
    {
        using var table = Sample();
        var csv = CsvExporter.ToCsv(table);

        Assert.Equal(
            "\"ID\";\"TEXT\";\"BETRAG\"\r\n"
            + "\"1\";\"Zeile \"\"eins\"\"\";\"1.5\"\r\n"
            + "\"2\";\"\";\"\"\r\n",
            csv);
    }

    [Fact]
    public void Save_WritesUtf8WithBom()
    {
        using var table = Sample();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        try
        {
            CsvExporter.Save(table, path);
            var bytes = File.ReadAllBytes(path);

            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, new[] { bytes[0], bytes[1], bytes[2] });
            Assert.StartsWith("\"ID\"", Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Render_AlignsColumns_AndShowsNull()
    {
        using var table = Sample();
        var text = TextTableRenderer.Render(table);
        var lines = text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("ID | TEXT         | BETRAG", lines[0]);
        Assert.Equal("---+--------------+-------", lines[1]);
        Assert.Equal("1  | Zeile \"eins\" | 1.5", lines[2]);
        Assert.Equal("2  | NULL         | NULL", lines[3]);
    }

    [Fact]
    public void Render_TruncatesLongValues_AndFlattensLineBreaks()
    {
        using var dt = new DataTable();
        dt.Columns.Add("V", typeof(object));
        dt.Rows.Add("a\r\nb\tc");
        dt.Rows.Add(new string('x', 20));

        var lines = TextTableRenderer.Render(dt, maxColumnWidth: 10).Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("a ¶ b c", lines[2]);
        Assert.Equal("xxxxxxxxx…", lines[3]);
    }
}
