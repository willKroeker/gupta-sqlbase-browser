namespace SqlBaseBrowser.Core;

/// <summary>Verbindungsparameter für einen SQLBase-Server.</summary>
public sealed record ConnectionSettings
{
    public const int DefaultPort = 2155;

    public string Host { get; init; } = "";

    public int Port { get; init; } = DefaultPort;

    public string Database { get; init; } = "";

    public string User { get; init; } = "";

    public string Password { get; init; } = "";

    /// <summary>Kurzform für Statusanzeigen, ohne Passwort.</summary>
    public string Describe() => $"{Host}:{Port}/{Database} als {User}";
}
