using System;
using System.Linq;
using Xunit;
using SqlBaseBrowser.Core.Data;

namespace SqlBaseBrowser.Core.Tests.Data;

public sealed class QueryExecutorTests : IDisposable
{
    private readonly SqliteConnectionFactory factory = new();
    private readonly QueryExecutor executor;

    public QueryExecutorTests()
    {
        executor = new QueryExecutor(factory);
        factory.Execute("CREATE TABLE T (ID INTEGER, NAME TEXT, DATA BLOB)");
        factory.Execute("INSERT INTO T VALUES (1, 'a', x'0A0B'), (2, NULL, NULL), (3, 'c', NULL)");
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public void Query_ReturnsAllRows_WhenBelowLimit()
    {
        var result = executor.Query("SELECT ID, NAME FROM T ORDER BY ID", 10);

        Assert.False(result.Truncated);
        Assert.Equal(3, result.Table.Rows.Count);
        Assert.Equal(["ID", "NAME"], result.Table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName));
    }

    [Fact]
    public void Query_StopsAtLimit_AndFlagsTruncation()
    {
        var result = executor.Query("SELECT ID FROM T ORDER BY ID", 2);

        Assert.True(result.Truncated);
        Assert.Equal(2, result.Table.Rows.Count);
    }

    [Fact]
    public void Query_ExactlyAtLimit_IsNotTruncated()
    {
        var result = executor.Query("SELECT ID FROM T", 3);

        Assert.False(result.Truncated);
    }

    [Fact]
    public void Query_MakesDuplicateColumnNamesUnique()
    {
        var result = executor.Query("SELECT 1 AS X, 2 AS x, 3 AS X", 1);

        Assert.Equal(["X", "x_2", "X_3"], result.Table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName));
    }

    [Fact]
    public void Query_ConvertsBlobToHex_AndNullToDbNull()
    {
        var result = executor.Query("SELECT DATA FROM T ORDER BY ID", 10);

        Assert.Equal("0x0A0B", result.Table.Rows[0][0]);
        Assert.Equal(DBNull.Value, result.Table.Rows[1][0]);
    }

    [Fact]
    public void Query_ColumnsAreTypedAsObject()
    {
        var result = executor.Query("SELECT ID FROM T", 1);

        Assert.Equal(typeof(object), result.Table.Columns[0].DataType);
    }

    [Fact]
    public void Query_RejectsNonPositiveLimit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => executor.Query("SELECT 1", 0));
    }

    [Fact]
    public void Execute_ReturnsAffectedRows()
    {
        Assert.Equal(2, executor.Execute("UPDATE T SET NAME = 'z' WHERE ID > 1"));
    }
}
