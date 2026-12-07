using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using SqlBaseBrowser.Core.Driver;

namespace SqlBaseBrowser.Core.Tests.Driver;

public sealed class DriverLocatorTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "sqlbase-locator-" + Guid.NewGuid().ToString("N"));
    private readonly string appDir;
    private readonly string programFiles;
    private readonly Dictionary<string, string> environment = [];

    public DriverLocatorTests()
    {
        appDir = Directory.CreateDirectory(Path.Combine(root, "app")).FullName;
        programFiles = Directory.CreateDirectory(Path.Combine(root, "pf")).FullName;
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private DriverLocator CreateLocator() =>
        new(appDir, [programFiles], name => environment.TryGetValue(name, out var v) ? v : null);

    private static string Touch(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
        return path;
    }

    [Fact]
    public void GetCandidates_FollowsDocumentedOrder()
    {
        var install = Directory.CreateDirectory(Path.Combine(programFiles, "Gupta", "SQLBase 12.1")).FullName;
        Directory.CreateDirectory(Path.Combine(programFiles, "Gupta", "TeamDeveloper"));
        environment[DriverLocator.DriverPathVariable] = @"C:\env\driver.dll";

        var candidates = CreateLocator().GetCandidates(@"C:\configured\driver.dll");

        Assert.Equal(
            [
                @"C:\configured\driver.dll",
                @"C:\env\driver.dll",
                Path.Combine(appDir, DriverLocator.AssemblyFileName),
                Path.Combine(appDir, "driver", DriverLocator.AssemblyFileName),
                Path.Combine(install, DriverLocator.AssemblyFileName),
            ],
            candidates);
    }

    [Fact]
    public void GetCandidates_AppendsFileNameForDirectories_AndStripsQuotes()
    {
        var candidates = CreateLocator().GetCandidates("\"" + appDir + "\"");

        Assert.Equal(Path.Combine(appDir, DriverLocator.AssemblyFileName), candidates[0]);
    }

    [Fact]
    public void Locate_ReturnsFirstExistingCandidate()
    {
        Touch(Path.Combine(appDir, "driver", DriverLocator.AssemblyFileName));
        var installed = Touch(Path.Combine(programFiles, "OpenText", "SQLBase", DriverLocator.AssemblyFileName));

        Assert.Equal(Path.Combine(appDir, "driver", DriverLocator.AssemblyFileName), CreateLocator().Locate(null));

        File.Delete(Path.Combine(appDir, "driver", DriverLocator.AssemblyFileName));
        Assert.Equal(installed, CreateLocator().Locate(null));
    }

    [Fact]
    public void LocateOrThrow_ListsSearchedPaths()
    {
        var ex = Assert.Throws<DriverNotFoundException>(() => CreateLocator().LocateOrThrow(null));

        Assert.Contains(Path.Combine(appDir, DriverLocator.AssemblyFileName), ex.SearchedPaths);
        Assert.Contains(DriverLocator.AssemblyFileName, ex.Message);
    }
}
