using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SqlBaseBrowser.Core.Driver;

/// <summary>
/// Sucht den proprietären Treiber <c>Gupta.SQLBase.Data.dll</c>. Er wird nicht mit dem Tool
/// ausgeliefert, sondern stammt aus der lizenzierten SQLBase-Installation des Anwenders.
/// </summary>
/// <remarks>
/// Reihenfolge: explizit konfigurierter Pfad → Umgebungsvariable <c>SQLBASE_DRIVER</c> →
/// Programmordner → Unterordner <c>driver</c> → SQLBase-Installationen unter Program Files.
/// </remarks>
public sealed class DriverLocator
{
    public const string AssemblyFileName = "Gupta.SQLBase.Data.dll";
    public const string DriverPathVariable = "SQLBASE_DRIVER";

    private static readonly string[] VendorFolders = ["Gupta", "OpenText", "Unify"];

    private readonly string appDirectory;
    private readonly IReadOnlyList<string> programFilesRoots;
    private readonly Func<string, string?> getEnvironmentVariable;

    public DriverLocator(string appDirectory, IReadOnlyList<string> programFilesRoots, Func<string, string?> getEnvironmentVariable)
    {
        this.appDirectory = appDirectory;
        this.programFilesRoots = programFilesRoots;
        this.getEnvironmentVariable = getEnvironmentVariable;
    }

    public static DriverLocator CreateDefault()
    {
        string[] roots =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        ];
        return new DriverLocator(
            AppDomain.CurrentDomain.BaseDirectory,
            [.. roots.Where(r => r.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)],
            Environment.GetEnvironmentVariable);
    }

    /// <summary>Liefert alle Kandidatenpfade in Prüfreihenfolge (ohne Existenzprüfung, ohne Duplikate).</summary>
    public IReadOnlyList<string> GetCandidates(string? configuredPath)
    {
        var candidates = new List<string>();

        AddIfSet(candidates, configuredPath);
        AddIfSet(candidates, getEnvironmentVariable(DriverPathVariable));
        candidates.Add(Path.Combine(appDirectory, AssemblyFileName));
        candidates.Add(Path.Combine(appDirectory, "driver", AssemblyFileName));

        foreach (var root in programFilesRoots)
            foreach (var vendor in VendorFolders)
                foreach (var dir in SafeEnumerateDirectories(Path.Combine(root, vendor)))
                    if (Path.GetFileName(dir).IndexOf("SQLBase", StringComparison.OrdinalIgnoreCase) >= 0)
                        candidates.Add(Path.Combine(dir, AssemblyFileName));

        return [.. candidates.Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Erster existierender Kandidat oder <c>null</c>.</summary>
    public string? Locate(string? configuredPath) =>
        GetCandidates(configuredPath).FirstOrDefault(File.Exists);

    /// <summary>Wie <see cref="Locate"/>, wirft aber mit allen geprüften Pfaden, falls nichts gefunden wurde.</summary>
    public string LocateOrThrow(string? configuredPath)
    {
        var candidates = GetCandidates(configuredPath);
        return candidates.FirstOrDefault(File.Exists) ?? throw new DriverNotFoundException(candidates);
    }

    private static void AddIfSet(List<string> candidates, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        var trimmed = path!.Trim().Trim('"');
        candidates.Add(Directory.Exists(trimmed) ? Path.Combine(trimmed, AssemblyFileName) : trimmed);
    }

    private static string[] SafeEnumerateDirectories(string path)
    {
        try
        {
            return Directory.Exists(path) ? Directory.GetDirectories(path) : [];
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }
}
