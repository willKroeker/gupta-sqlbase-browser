using Xunit;
using SqlBaseBrowser.Core.Data;

namespace SqlBaseBrowser.Core.Tests.Data;

public sealed class SqlTextTests
{
    [Theory]
    [InlineData("select * from x", "SELECT")]
    [InlineData("  \r\n  Update x set a = 1", "UPDATE")]
    [InlineData("-- Kommentar\nDELETE FROM x", "DELETE")]
    [InlineData("/* mehr-\nzeilig */ WITH a AS (SELECT 1) SELECT * FROM a", "WITH")]
    [InlineData("-- nur Kommentar", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void FirstKeyword_SkipsWhitespaceAndComments(string? sql, string expected)
    {
        Assert.Equal(expected, SqlText.FirstKeyword(sql));
    }

    [Theory]
    [InlineData("SELECT 1", true)]
    [InlineData("with x as (select 1) select * from x", true)]
    [InlineData("/* SELECT */ DROP TABLE x", false)]
    [InlineData("INSERT INTO x VALUES (1)", false)]
    public void IsReadOnly_DetectsReadingStatements(string sql, bool expected)
    {
        Assert.Equal(expected, SqlText.IsReadOnly(sql));
    }

    [Theory]
    [InlineData("  SELECT 1 ;  ", "SELECT 1")]
    [InlineData("SELECT 1;;", "SELECT 1")]
    [InlineData(null, "")]
    public void Normalize_TrimsWhitespaceAndSemicolons(string? sql, string expected)
    {
        Assert.Equal(expected, SqlText.Normalize(sql));
    }

    [Theory]
    [InlineData("SYSADM", "SYSADM")]
    [InlineData("_A1", "_A1")]
    [InlineData("MY TABLE", "\"MY TABLE\"")]
    [InlineData("A\"B", "\"A\"\"B\"")]
    [InlineData("1ABC", "\"1ABC\"")]
    public void QuoteIdentifier_QuotesOnlyWhenNeeded(string identifier, string expected)
    {
        Assert.Equal(expected, SqlText.QuoteIdentifier(identifier));
    }

    [Fact]
    public void QuoteLiteral_EscapesSingleQuotes()
    {
        Assert.Equal("'O''Brien'", SqlText.QuoteLiteral("O'Brien"));
    }
}
