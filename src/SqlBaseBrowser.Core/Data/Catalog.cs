using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using SqlBaseBrowser.Core.Export;

namespace SqlBaseBrowser.Core.Data;

/// <summary>Zugriff auf den SQLBase-Systemkatalog (SYSADM.SYSTABLES / SYSCOLUMNS).</summary>
public static class Catalog
{
    public const string TablesSql =
        "SELECT CREATOR, NAME, TYPE, SYSTEM, ROWCOUNT FROM SYSADM.SYSTABLES ORDER BY CREATOR, NAME";

    public static string ColumnsSql(TableInfo table) =>
        "SELECT COLNO, NAME, COLTYPE, LENGTH, SCALE, NULLS, REMARKS FROM SYSADM.SYSCOLUMNS"
        + " WHERE TBCREATOR = " + SqlText.QuoteLiteral(table.Creator)
        + " AND TBNAME = " + SqlText.QuoteLiteral(table.Name)
        + " ORDER BY COLNO";

    public static string SelectSql(TableInfo table, string? whereCondition)
    {
        var sql = "SELECT * FROM " + table.QualifiedName;
        var condition = whereCondition?.Trim() ?? "";
        return condition.Length > 0 ? sql + " WHERE " + condition : sql;
    }

    public static IReadOnlyList<TableInfo> ReadTables(DataTable table) =>
        [.. table.Rows.Cast<DataRow>().Select(row => new TableInfo
        {
            Creator = Text(row["CREATOR"]),
            Name = Text(row["NAME"]),
            Type = Text(row["TYPE"]),
            IsSystem = Text(row["SYSTEM"]) == "Y",
            RowCount = ValueFormatter.Format(row["ROWCOUNT"]),
        })];

    private static string Text(object value) => value is DBNull ? "" : Convert.ToString(value)!.Trim();
}
