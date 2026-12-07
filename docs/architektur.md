# Architektur

## Überblick

Die Lösung besteht aus drei Projekten. Die gesamte Logik, die sich ohne Oberfläche und ohne
SQLBase-Server prüfen lässt, liegt in `SqlBaseBrowser.Core`. Die WPF-Anwendung ist eine dünne
Schicht für Darstellung und Bedienung.

```mermaid
flowchart LR
    subgraph app["SqlBaseBrowser (WPF, net48)"]
        UI["MainWindow"]
    end

    subgraph core["SqlBaseBrowser.Core (netstandard2.0)"]
        Driver["Driver<br/>DriverLocator, SqlBaseDriver"]
        Data["Data<br/>QueryExecutor, Catalog, SqlText"]
        Export["Export<br/>CsvExporter, TextTableRenderer"]
        Settings["Settings<br/>SettingsStore"]
    end

    Tests["SqlBaseBrowser.Core.Tests<br/>(xUnit, net48 + net10.0)"]
    Gupta[("Gupta.SQLBase.Data.dll<br/>proprietär, zur Laufzeit")]
    Server[("SQLBase-Server")]

    UI --> Driver & Data & Export & Settings
    Driver -. "Assembly.LoadFrom" .-> Gupta
    Data --> Gupta --> Server
    Tests --> core
```

## Projektstruktur

```text
├── src/
│   ├── SqlBaseBrowser/            WPF-Oberfläche (net48)
│   └── SqlBaseBrowser.Core/       Treiber, Abfragen, Katalog, Export, Einstellungen (netstandard2.0)
├── tests/
│   └── SqlBaseBrowser.Core.Tests/ xUnit-Tests (net48 + net10.0)
├── build/                         Release-Packaging (MSBuild-Target, Beigaben fürs ZIP)
├── docs/                          Dokumentation
└── .github/                       Workflows, Dependabot, Issue-/PR-Vorlagen
```

## Designentscheidungen

### Treiber zur Laufzeit laden

**Problem:** Der ADO.NET-Treiber `Gupta.SQLBase.Data.dll` ist proprietär. Er darf weder ins
Repository noch ins Release-Paket, und ohne ihn ließe sich ein fest referenzierendes Projekt
weder in der CI bauen noch testen.

**Lösung:** Der Code kennt nur `System.Data.Common.DbConnection`. `SqlBaseDriver` lädt die
Assembly per `Assembly.LoadFrom`, sucht die Typen `Gupta.SQLBase.Data.SQLBaseConnection` und
`SQLBaseConnectionStringBuilder` und befüllt den Builder per Reflection
(`DataSource`, `Port`, `InitialCatalog`, `User`, `Password`, `AutoCommit`). So bleibt die
Connection-String-Syntax Sache des Treibers.

`LoadFrom` (statt `Load(byte[])`) sorgt dafür, dass eventuelle Abhängigkeiten des Treibers aus
dessen Ordner nachgeladen werden.

```mermaid
sequenceDiagram
    participant UI as MainWindow
    participant Loc as DriverLocator
    participant Drv as SqlBaseDriver
    participant Exe as QueryExecutor
    participant DB as SQLBase

    UI->>Loc: LocateOrThrow(gespeicherter Pfad)
    Loc-->>UI: Pfad zur DLL
    UI->>Drv: Load(Pfad)
    UI->>Drv: CreateFactory(Verbindungsdaten)
    Drv-->>UI: IDbConnectionFactory
    UI->>Exe: Query(SYSTABLES-Abfrage)
    Exe->>DB: Open, ExecuteReader
    DB-->>Exe: Zeilen
    Exe-->>UI: QueryResult
```

### Testbarkeit ohne SQLBase

`QueryExecutor` arbeitet gegen `IDbConnectionFactory`. In den Tests liefert eine Factory
In-Memory-SQLite-Verbindungen (`Microsoft.Data.Sqlite`). Damit werden das echte ADO.NET-Verhalten
von Zeilengrenze, eindeutigen Spaltennamen, Binär- und NULL-Werten geprüft, ohne Server und ohne
proprietären Treiber. SQLBase-spezifisch sind nur die Katalogabfragen in `Catalog`; deren
Zuordnung wird mit vorgefertigten `DataTable`s getestet.

### Robust gegen unbekannte Datentypen

Alle Ergebnisspalten sind vom Typ `object`, Binärwerte werden als `0x…`-Hex-String dargestellt.
So bricht die Anzeige nie an einem Provider-Typ, den WPF nicht darstellen kann. Formatierung für
Export und Text-Ansicht ist kulturunabhängig (`InvariantCulture`), damit CSV-Dateien
reproduzierbar sind.

### Kurzlebige Verbindungen

Jede Abfrage öffnet eine eigene Verbindung und schließt sie wieder. Das ist für ein
Browse-Werkzeug ausreichend schnell, vermeidet hängende Sperren auf dem Server und macht parallele
Abfragen (Daten und Spalten gleichzeitig) unproblematisch.

### Zielplattform .NET Framework 4.8

Der Treiber ist eine .NET-Framework-Assembly. net48 ist auf jedem aktuellen Windows vorinstalliert,
das Release-Paket ist dadurch ein kleines ZIP ohne Laufzeitabhängigkeiten. `Core` zielt auf
netstandard2.0, damit die Logik zusätzlich unter aktuellem .NET getestet werden kann und ein
späterer Wechsel der Oberfläche offen bleibt.
