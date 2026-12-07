# Changelog

Alle nennenswerten Änderungen an diesem Projekt werden hier dokumentiert.

Das Format basiert auf [Keep a Changelog](https://keepachangelog.com/de/1.1.0/),
die Versionierung folgt [Semantic Versioning](https://semver.org/lang/de/).

## [Unreleased]

## [1.0.1] - 2026-12-07

### Geändert

- Fehlerbehandlung beim Laden/Speichern von Einstellungen, beim CSV-Export und beim Laden des
  Treibers fängt nur noch die erwarteten Ausnahmen ab; unerwartete Fehler bleiben sichtbar
- CodeQL nutzt eine eigene Konfiguration; die Regel `cs/path-combine` ist begründet ausgeschlossen

### Behoben

- Prüfsummen-Datei `.sha256` im Release hat jetzt LF-Zeilenenden, sodass `sha256sum -c` auch unter
  Linux und Git Bash funktioniert
- Release-Notizen enthalten keine Link-Definitionen aus dem CHANGELOG mehr

## [1.0.0] - 2026-12-07

### Hinzugefügt

- Erste öffentliche Version
- Katalog-Browser für Tabellen und Views aus `SYSADM.SYSTABLES` mit Filter, geschätzter
  Zeilenzahl und Umschaltern für System-Tabellen und Views
- Datenansicht mit optionaler `WHERE`-Bedingung und konfigurierbarer Zeilengrenze
- Spaltenansicht aus `SYSADM.SYSCOLUMNS`
- SQL-Editor (F5 / Strg+Enter, auch für Markierungen) mit Grid- und Text-Ansicht
- Nur-lesend-Modus als Standard; ändernde Anweisungen nur nach Bestätigung
- CSV-Export (Semikolon, UTF-8 mit BOM)
- Treiber `Gupta.SQLBase.Data.dll` wird zur Laufzeit gesucht und geladen (Programmordner,
  Unterordner `driver`, `SQLBASE_DRIVER`, SQLBase-Installationen, Auswahl per Dialog)
- Vorbelegung über `SQLBASE_*`-Umgebungsvariablen; letzte Verbindung wird ohne Passwort
  gespeichert

[Unreleased]: https://github.com/willKroeker/gupta-sqlbase-browser/compare/v1.0.1...develop
[1.0.1]: https://github.com/willKroeker/gupta-sqlbase-browser/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/willKroeker/gupta-sqlbase-browser/releases/tag/v1.0.0
