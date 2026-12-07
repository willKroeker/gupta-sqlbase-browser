namespace SqlBaseBrowser.Core.Settings;

/// <summary>Gesamte Anwendungseinstellung. Das Passwort wird nie persistiert.</summary>
public sealed record AppSettings
{
    public const int DefaultMaxRows = 1000;

    public ConnectionSettings Connection { get; init; } = new();

    /// <summary>Optionaler Pfad zur Treiber-DLL oder zu ihrem Ordner.</summary>
    public string? DriverPath { get; init; }

    public int MaxRows { get; init; } = DefaultMaxRows;
}
