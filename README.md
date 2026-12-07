# SQLBase Browser

[![CI](https://github.com/willKroeker/gupta-sqlbase-browser/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/willKroeker/gupta-sqlbase-browser/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/willKroeker/gupta-sqlbase-browser?include_prereleases&sort=semver)](https://github.com/willKroeker/gupta-sqlbase-browser/releases)
[![Lizenz: MIT](https://img.shields.io/badge/Lizenz-MIT-blue.svg)](LICENSE)

Ein schlanker Windows-Browser für **Gupta/OpenText SQLBase**-Datenbanken: Tabellen finden, Daten
filtern, SQL ausführen und Ergebnisse als CSV exportieren – ohne SQLTalk und ohne Installation.

Entstanden bei der Vorbereitung einer Datenmigration aus einem gewachsenen SQLBase-Bestand: Wer
Altdaten sichten, Strukturen verstehen oder Stichproben ziehen muss, braucht ein Werkzeug, das
schnell startet und sich wie ein modernes Datenbank-Tool anfühlt.

## Funktionen

- **Katalog-Browser** – alle Tabellen und Views aus `SYSADM.SYSTABLES` mit geschätzter
  Zeilenzahl, Volltextfilter, System-Tabellen und Views ein-/ausblendbar
- **Datenansicht** – Tabelleninhalt mit optionaler `WHERE`-Bedingung und konfigurierbarer
  Zeilengrenze
- **Spaltenansicht** – Typ, Länge, Nullbarkeit und Kommentare aus `SYSADM.SYSCOLUMNS`
- **SQL-Editor** – Ausführen mit <kbd>F5</kbd> oder <kbd>Strg</kbd>+<kbd>Enter</kbd>, auch nur
  die Markierung; Ergebnis als Grid oder ausgerichteter Text
- **Nur-lesend-Modus** (Standard) – lässt nur `SELECT`/`WITH` zu; ändernde Anweisungen erst nach
  Abschalten und Bestätigung
- **CSV-Export** – Semikolon-getrennt, UTF-8 mit BOM, öffnet sauber in Excel
- **Merkt sich die letzte Verbindung** – ohne Passwort

## Schnellstart

1. **Herunterladen:** `SqlBaseBrowser-<version>-win.zip` von der
   [Release-Seite](https://github.com/willKroeker/gupta-sqlbase-browser/releases/latest) laden
   und entpacken.
2. **Treiber bereitstellen:** `Gupta.SQLBase.Data.dll` aus deiner SQLBase-Installation neben
   `SqlBaseBrowser.exe` oder in den Unterordner `driver` kopieren.
   Details: [docs/treiber.md](docs/treiber.md).
3. **Starten:** `SqlBaseBrowser.exe` öffnen, Host, Port (Standard `2155`), Datenbank, Benutzer und
   Passwort eintragen, **Verbinden**.

> [!IMPORTANT]
> Der ADO.NET-Treiber `Gupta.SQLBase.Data.dll` ist proprietär und **nicht** Teil dieses Projekts.
> Du brauchst eine lizenzierte SQLBase-Installation (Client oder Server), aus der du ihn
> entnimmst.

**Voraussetzungen:** Windows 10/11 mit .NET Framework 4.8 (bei aktuellen Windows-Versionen
vorinstalliert) und Netzwerkzugriff auf den SQLBase-Server.

## Konfiguration

Die Felder im Fenster lassen sich über Umgebungsvariablen vorbelegen – praktisch für
wiederkehrende Verbindungen oder Verknüpfungen auf dem Desktop:

| Variable           | Bedeutung                                                            |
| ------------------ | -------------------------------------------------------------------- |
| `SQLBASE_HOST`     | Server-Hostname oder IP                                              |
| `SQLBASE_PORT`     | Port (Standard `2155`)                                               |
| `SQLBASE_DATABASE` | Datenbankname                                                        |
| `SQLBASE_USER`     | Benutzer                                                             |
| `SQLBASE_PASSWORD` | Passwort – ist es gesetzt, verbindet das Tool beim Start automatisch |
| `SQLBASE_DRIVER`   | Pfad zur Treiber-DLL oder zu ihrem Ordner                            |

Die zuletzt verwendeten Werte (ohne Passwort) liegen in
`%APPDATA%\SqlBaseBrowser\settings.ini`. Umgebungsvariablen haben Vorrang.

## Sicherheitshinweise

- Der Nur-lesend-Modus ist ein **Schutz vor Versehen, keine Sicherheitsgrenze**. Er prüft nur das
  erste Schlüsselwort. Für echten Schreibschutz einen Datenbankbenutzer mit reinen Leserechten
  verwenden.
- Ändernde Anweisungen laufen mit **Autocommit** – es gibt kein Rollback.
- Das Passwort wird nie auf die Festplatte geschrieben.

## Dokumentation

| Dokument                                   | Inhalt                                     |
| ------------------------------------------ | ------------------------------------------ |
| [docs/treiber.md](docs/treiber.md)         | Treiber finden, einrichten, Fehlerbehebung |
| [docs/architektur.md](docs/architektur.md) | Aufbau, Projekte, Designentscheidungen     |
| [docs/entwicklung.md](docs/entwicklung.md) | Bauen, Testen, Branching, Release-Prozess  |
| [CHANGELOG.md](CHANGELOG.md)               | Änderungen je Version                      |
| [CONTRIBUTING.md](CONTRIBUTING.md)         | Mitwirken                                  |

## Lizenz und Marken

Veröffentlicht unter der [MIT-Lizenz](LICENSE).

Gupta, SQLBase und OpenText sind Marken der jeweiligen Rechteinhaber. Dieses Projekt ist ein
unabhängiges Community-Werkzeug und steht in keiner Verbindung zu ihnen; es wird weder von ihnen
unterstützt noch geprüft.
