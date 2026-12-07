# Entwicklung

## Voraussetzungen

- Windows 10/11
- [.NET SDK 10](https://dotnet.microsoft.com/download) (Version siehe `global.json`)
- .NET Framework 4.8 Developer Pack (in Visual Studio 2022+ enthalten)
- Optional für manuelle Tests: ein SQLBase-Server und `Gupta.SQLBase.Data.dll` im Ordner
  `src/SqlBaseBrowser/bin/Debug/net48/driver/` (per `.gitignore` ausgeschlossen)

## Bauen und Testen

```bash
dotnet build SqlBaseBrowser.slnx
dotnet test SqlBaseBrowser.slnx
dotnet run --project src/SqlBaseBrowser
```

Die Tests laufen gegen **net48** (Laufzeit der App) und **net10.0**. Sie brauchen weder SQLBase
noch den proprietären Treiber; Datenbankzugriffe werden mit In-Memory-SQLite geprüft.

Release-Paket lokal erzeugen (landet in `artifacts/`):

```bash
dotnet publish src/SqlBaseBrowser -c Release -p:Version=1.2.3-local -p:CreateReleaseZip=true
```

## Code-Konventionen

- Zentrale Build-Einstellungen in `Directory.Build.props`, Paketversionen in
  `Directory.Packages.props` (Central Package Management)
- Stil wird über `.editorconfig` beim Build geprüft; in der CI gelten Warnungen als Fehler
  (`ContinuousIntegrationBuild=true` lokal setzen, um das nachzustellen)
- Private Felder in camelCase ohne Unterstrich, `record` + `init` für Daten
- Neue Logik gehört nach `SqlBaseBrowser.Core` – mit Tests

## Branching (GitFlow)

```mermaid
gitGraph
    commit id: "v1.0.0" tag: "v1.0.0"
    branch develop
    checkout develop
    branch feature/xyz
    checkout feature/xyz
    commit id: "Feature"
    checkout develop
    merge feature/xyz
    branch release/1.1.0
    checkout release/1.1.0
    commit id: "CHANGELOG"
    checkout main
    merge release/1.1.0 tag: "v1.1.0"
    checkout develop
    merge release/1.1.0
```

| Branch      | Zweck                                        | Merge nach           |
| ----------- | -------------------------------------------- | -------------------- |
| `main`      | Veröffentlichter Stand, jeder Commit getaggt | –                    |
| `develop`   | Integrationsstand für das nächste Release    | `release/*`          |
| `feature/*` | Neue Funktionen, Verbesserungen              | `develop` (per PR)   |
| `release/*` | Release-Vorbereitung (Version, CHANGELOG)    | `main` und `develop` |
| `hotfix/*`  | Dringende Korrekturen auf Basis von `main`   | `main` und `develop` |

### Branch-Schutz

`main` ist per Ruleset *main schützen* geschützt:

- Änderungen nur per Pull Request (Merge-Commit), keine direkten Pushes
- Pflicht-Checks `Build & Test` (CI) und `Analyse (C#)` (CodeQL), Branch muss aktuell sein
- Kein Force-Push, kein Löschen

Tags sind davon nicht betroffen – das Taggen auf `main` für ein Release funktioniert wie
beschrieben. `develop` ist der Standard-Branch des Repositorys.

## CI/CD

| Workflow      | Auslöser                                                              | Ergebnis                                                            |
| ------------- | --------------------------------------------------------------------- | ------------------------------------------------------------------- |
| `ci.yml`      | Push auf `main`, `develop`, `feature/*`, `release/*`, `hotfix/*`; PRs | Build, Tests (net48 + net10.0), Testergebnisse und ZIP als Artefakt |
| `release.yml` | Tag `v*.*.*`                                                          | Build, Tests, ZIP + SHA-256, Build-Provenance, GitHub-Release       |
| `codeql.yml`  | Push/PR auf `main`/`develop`, wöchentlich                             | Statische Sicherheitsanalyse                                        |
| Dependabot    | wöchentlich                                                           | PRs gegen `develop` für NuGet und Actions                           |

## Release

Versionen folgen [Semantic Versioning](https://semver.org/lang/de/). Die Version wird
ausschließlich aus dem Git-Tag abgeleitet – es gibt keine Versionsnummer im Code, die gepflegt
werden müsste.

1. Release-Branch anlegen:

   ```bash
   git switch develop && git pull
   git switch -c release/1.1.0
   ```

2. In `CHANGELOG.md` den Abschnitt `[Unreleased]` in `[1.1.0] - JJJJ-MM-TT` umbenennen, einen
   neuen leeren `[Unreleased]`-Abschnitt anlegen und die Vergleichslinks unten ergänzen. Commit.
3. Pull Request `release/1.1.0` → `main`, nach grüner CI mergen.
4. Auf `main` taggen und pushen – das startet den Release-Workflow:

   ```bash
   git switch main && git pull
   git tag -a v1.1.0 -m "SQLBase Browser 1.1.0"
   git push origin v1.1.0
   ```

5. `main` zurück nach `develop` mergen.

Der Release-Workflow übernimmt den passenden CHANGELOG-Abschnitt als Release-Notiz und hängt
`SqlBaseBrowser-1.1.0-win.zip` samt `.sha256` an. Tags mit Suffix (z. B. `v1.1.0-rc.1`) werden als
**Pre-Release** veröffentlicht und dürfen auch von `release/*` stammen; stabile Tags müssen auf
einen Commit in `main` zeigen.

Die Herkunft eines Downloads lässt sich prüfen mit:

```bash
gh attestation verify SqlBaseBrowser-1.1.0-win.zip --repo willKroeker/gupta-sqlbase-browser
```
