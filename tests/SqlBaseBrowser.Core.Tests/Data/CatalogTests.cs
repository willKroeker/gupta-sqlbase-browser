using System;
using System.Data;
using Xunit;
using SqlBaseBrowser.Core.Data;

namespace SqlBaseBrowser.Core.Tests.Data;

public sealed class CatalogTests
{
    private static readonly TableInfo Table = new() { Creator = "SYSADM", Name = "O'NEIL", Type = "T" };

    [Fact]
    public void ReadTables_MapsAndTrimsCatalogRows()
    {
        using var dt = new DataTable();
        foreach (var name in new[] { "CREATOR", "NAME", "TYPE", "SYSTEM", "ROWCOUNT" })
            dt.Columns.Add(name, typeof(object));

        dt.Rows.Add("SYSADM  ", "KUNDE ", "T", "N", 42);
        dt.Rows.Add("SYSADM", "SYSTABLES", "V", "Y", DBNull.Value);

        var tables = Catalog.ReadTables(dt);

        Assert.Equal(2, tables.Count);
        Assert.Equal(new TableInfo { Creator = "SYSADM", Name = "KUNDE", Type = "T", IsSystem = false, RowCount = "42" }, tables[0]);
        Assert.True(tables[1].IsSystem);
        Assert.True(tables[1].IsView);
        Assert.Equal("", tables[1].RowCount);
    }

    [Fact]
    public void ColumnsSql_EscapesLiterals()
    {
        Assert.Contains("TBNAME = 'O''NEIL'", Catalog.ColumnsSql(Table));
    }

    [Theory]
    [InlineData(null, "SELECT * FROM SYSADM.\"O'NEIL\"")]
    [InlineData("   ", "SELECT * FROM SYSADM.\"O'NEIL\"")]
    [InlineData(" ID > 5 ", "SELECT * FROM SYSADM.\"O'NEIL\" WHERE ID > 5")]
    public void SelectSql_AppendsOptionalWhere(string? where, string expected)
    {
        Assert.Equal(expected, Catalog.SelectSql(Table, where));
    }

    [Fact]
    public void TableInfo_DisplayAndQualifiedName()
    {
        var table = new TableInfo { Creator = "SYSADM", Name = "MY TAB" };

        Assert.Equal("SYSADM.MY TAB", table.DisplayName);
        Assert.Equal("SYSADM.\"MY TAB\"", table.QualifiedName);
    }
}
