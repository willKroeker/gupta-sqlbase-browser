using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using SqlBaseBrowser.Core.Settings;

namespace SqlBaseBrowser.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), "sqlbase-settings-" + Guid.NewGuid().ToString("N"), "settings.ini");

    public void Dispose()
    {
        var dir = Path.GetDirectoryName(path)!;
        if (Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }

    [Fact]
    public void Load_ReturnsDefaults_WhenFileMissing()
    {
        Assert.Equal(new AppSettings(), new SettingsStore(path).Load());
    }

    [Fact]
    public void SaveAndLoad_RoundTripsEverythingExceptPassword()
    {
        var store = new SettingsStore(path);
        var settings = new AppSettings
        {
            Connection = new ConnectionSettings { Host = "srv", Port = 2200, Database = "DB", User = "SYSADM", Password = "geheim" },
            DriverPath = @"C:\SQLBase\Gupta.SQLBase.Data.dll",
            MaxRows = 500,
        };

        store.Save(settings);

        Assert.DoesNotContain("geheim", File.ReadAllText(path));
        Assert.Equal(settings with { Connection = settings.Connection with { Password = "" } }, store.Load());
    }

    [Fact]
    public void Parse_IgnoresCommentsBlanksAndInvalidLines()
    {
        var values = SettingsStore.Parse(["# Kommentar", "; auch", "", "ohneGleich", "=leer", " Host = srv ", "Pfad=a=b"]);

        Assert.Equal(2, values.Count);
        Assert.Equal("srv", values["host"]);
        Assert.Equal("a=b", values["Pfad"]);
    }

    [Fact]
    public void Load_FallsBackOnInvalidNumbers()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllLines(path, ["Port=abc", "MaxRows=-5"]);

        var settings = new SettingsStore(path).Load();

        Assert.Equal(ConnectionSettings.DefaultPort, settings.Connection.Port);
        Assert.Equal(AppSettings.DefaultMaxRows, settings.MaxRows);
    }

    [Fact]
    public void ApplyEnvironment_OverridesOnlySetVariables()
    {
        var env = new Dictionary<string, string>
        {
            [SettingsStore.EnvHost] = " envhost ",
            [SettingsStore.EnvPassword] = "pw",
            [SettingsStore.EnvPort] = "nope",
            [SettingsStore.EnvUser] = "   ",
        };
        var baseline = new AppSettings { Connection = new ConnectionSettings { Host = "h", Port = 1, User = "u", Database = "d" } };

        var result = SettingsStore.ApplyEnvironment(baseline, n => env.TryGetValue(n, out var v) ? v : null);

        Assert.Equal(new ConnectionSettings { Host = "envhost", Port = 1, User = "u", Database = "d", Password = "pw" }, result.Connection);
        Assert.Null(result.DriverPath);
    }
}
