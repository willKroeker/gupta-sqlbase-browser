using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlBaseBrowser.Core.Driver;

/// <summary>Der Gupta-ADO.NET-Treiber wurde an keinem der geprüften Orte gefunden.</summary>
public sealed class DriverNotFoundException : Exception
{
    public DriverNotFoundException(IReadOnlyList<string> searchedPaths)
        : base(BuildMessage(searchedPaths))
    {
        SearchedPaths = searchedPaths;
    }

    public IReadOnlyList<string> SearchedPaths { get; }

    private static string BuildMessage(IReadOnlyList<string> paths) =>
        $"Der SQLBase-Treiber '{DriverLocator.AssemblyFileName}' wurde nicht gefunden. Geprüft:"
        + Environment.NewLine
        + string.Join(Environment.NewLine, paths.Select(p => "  " + p));
}
