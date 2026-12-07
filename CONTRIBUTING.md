# Mitwirken

Danke für dein Interesse! Fehlerberichte, Ideen und Pull Requests sind willkommen.

## Fehler und Wünsche

- **Fehler:** Issue mit der Vorlage *Fehler melden* anlegen. Bitte App- und Treiberversion
  angeben (Fenstertitel bzw. Statusleiste).
- **Ideen:** Issue mit der Vorlage *Funktionswunsch* – am besten mit dem konkreten
  Anwendungsfall.
- **Sicherheitslücken** bitte nicht öffentlich, sondern wie in [SECURITY.md](SECURITY.md)
  beschrieben melden.

> [!CAUTION]
> Bitte niemals Zugangsdaten, Hostnamen, Kundendaten oder die proprietäre
> `Gupta.SQLBase.Data.dll` in Issues, Screenshots oder Commits hochladen.

## Pull Requests

1. Repository forken und von `develop` einen Branch `feature/<kurzbeschreibung>` anlegen.
2. Änderung umsetzen; neue Logik gehört nach `src/SqlBaseBrowser.Core` und bekommt Tests.
3. Lokal prüfen:

   ```bash
   dotnet build SqlBaseBrowser.slnx -p:ContinuousIntegrationBuild=true
   dotnet test SqlBaseBrowser.slnx
   ```

4. `CHANGELOG.md` unter `[Unreleased]` ergänzen.
5. Pull Request gegen `develop` öffnen.

Details zu Aufbau, Konventionen und Release-Prozess: [docs/entwicklung.md](docs/entwicklung.md)
und [docs/architektur.md](docs/architektur.md).

Mit dem Einreichen eines Pull Requests stimmst du zu, dass dein Beitrag unter der
[MIT-Lizenz](LICENSE) veröffentlicht wird.
