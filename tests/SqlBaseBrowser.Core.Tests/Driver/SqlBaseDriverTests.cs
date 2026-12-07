using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Xunit;
using SqlBaseBrowser.Core.Driver;

namespace SqlBaseBrowser.Core.Tests.Driver;

public sealed class SqlBaseDriverTests
{
    [Fact]
    public void BuildConnectionString_SetsDriverPropertiesViaReflection()
    {
        var driver = new SqlBaseDriver(typeof(SqliteConnection), typeof(FakeBuilder), "test", "1.0");
        var settings = new ConnectionSettings { Host = "srv", Port = 2155, Database = "DB", User = "SYSADM", Password = "geheim" };

        Assert.Equal("srv|2155|DB|SYSADM|geheim|True", driver.BuildConnectionString(settings));
    }

    [Fact]
    public void BuildConnectionString_FailsClearly_WhenPropertyMissing()
    {
        var driver = new SqlBaseDriver(typeof(SqliteConnection), typeof(IncompleteBuilder), "test", "1.0");

        var ex = Assert.Throws<InvalidOperationException>(() => driver.BuildConnectionString(new ConnectionSettings()));
        Assert.Contains("'Port'", ex.Message);
    }

    [Fact]
    public void Constructor_RejectsNonDbConnectionTypes()
    {
        Assert.Throws<InvalidOperationException>(() => new SqlBaseDriver(typeof(string), typeof(FakeBuilder), "test", "1.0"));
    }

    [Fact]
    public void Load_RejectsAssemblyWithoutDriverTypes()
    {
        var foreign = typeof(SqliteConnection).Assembly.Location;

        var ex = Assert.Throws<InvalidOperationException>(() => SqlBaseDriver.Load(foreign));
        Assert.Contains(SqlBaseDriver.ConnectionTypeName, ex.Message);
    }

    [Fact]
    public void Load_ThrowsForMissingFile()
    {
        Assert.Throws<FileNotFoundException>(() => SqlBaseDriver.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dll")));
    }

    // Nachbildung von Gupta.SQLBase.Data.SQLBaseConnectionStringBuilder (Port ist dort ushort).
    public sealed class FakeBuilder
    {
        public string DataSource { get; set; } = "";

        public ushort Port { get; set; }

        public string InitialCatalog { get; set; } = "";

        public string User { get; set; } = "";

        public string Password { get; set; } = "";

        public bool AutoCommit { get; set; }

        public string ConnectionString => string.Join("|", DataSource, Port, InitialCatalog, User, Password, AutoCommit);
    }

    public sealed class IncompleteBuilder
    {
        public string DataSource { get; set; } = "";

        public string ConnectionString => DataSource;
    }
}
