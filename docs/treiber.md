# Treiber einrichten

Der SQLBase Browser spricht die Datenbank über den offiziellen ADO.NET-Treiber
**`Gupta.SQLBase.Data.dll`** an. Diese Assembly ist proprietär (Gupta/Unify/OpenText) und darf
nicht mit diesem Open-Source-Projekt verteilt werden. Du entnimmst sie deiner eigenen,
lizenzierten SQLBase-Installation.

## Woher bekomme ich den Treiber?

Der Treiber wird mit SQLBase (Server oder Client-Komponenten) installiert, typischerweise unter:

```text
C:\Program Files\Gupta\SQLBase <Version>\Gupta.SQLBase.Data.dll
C:\Program Files (x86)\Gupta\SQLBase <Version>\Gupta.SQLBase.Data.dll
```

Je nach Version und Hersteller-Branding kann der Herstellerordner auch `OpenText` oder `Unify`
heißen.

Getestet mit Treiberversion **12.0.2** (SQLBase 12). Ältere und neuere Versionen sollten
funktionieren, solange sie die Typen `SQLBaseConnection` und `SQLBaseConnectionStringBuilder` im
Namespace `Gupta.SQLBase.Data` enthalten – Rückmeldungen dazu gern als Issue.

## Wie findet das Tool den Treiber?

Beim ersten Verbinden wird der Treiber gesucht und geladen. Es gewinnt der erste Treffer:

```mermaid
flowchart TD
    A["Über „Treiber…“ gewählter Pfad<br/>(gespeichert in settings.ini)"] --> B
    B["Umgebungsvariable SQLBASE_DRIVER<br/>(Datei oder Ordner)"] --> C
    C["Neben SqlBaseBrowser.exe"] --> D
    D["Unterordner driver"] --> E
    E["Program Files › Gupta / OpenText / Unify › *SQLBase*"] --> F
    F["Nicht gefunden:<br/>Hinweis mit allen geprüften Pfaden"]
```

Die geladene Treiberversion steht rechts in der Statusleiste; der Tooltip zeigt den Pfad.

## Einrichtung – drei Varianten

### 1. Datei kopieren (empfohlen für den Alltag)

`Gupta.SQLBase.Data.dll` in den Ordner `driver` neben `SqlBaseBrowser.exe` kopieren. Bei einem
Update des Tools den Ordner `driver` einfach behalten.

### 2. Im Tool auswählen

Auf **Treiber…** klicken und die DLL wählen. Der Pfad wird in
`%APPDATA%\SqlBaseBrowser\settings.ini` gespeichert. Ist bereits ein Treiber geladen, wirkt ein
Wechsel erst nach einem Neustart (.NET Framework kann geladene Assemblies nicht entladen).

### 3. Umgebungsvariable

```bat
setx SQLBASE_DRIVER "C:\Program Files\Gupta\SQLBase 12.0"
```

## Fehlerbehebung

| Meldung                                            | Ursache / Lösung                                                                                                                          |
| -------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| *SQLBase-Treiber nicht gefunden*                   | Keiner der Suchorte enthält die DLL. Variante 1 oder 2 nutzen.                                                                            |
| *Typ 'Gupta.SQLBase.Data.SQLBaseConnection' fehlt* | Die gewählte DLL ist nicht der ADO.NET-Treiber (z. B. eine andere Gupta-DLL).                                                             |
| *Der Treiber-Typ … hat keine Eigenschaft '…'*      | Treiberversion mit abweichender API. Bitte Issue mit Treiberversion anlegen.                                                              |
| *Datei oder Assembly … wurde nicht gefunden*       | Der Treiber hat weitere Abhängigkeiten. DLL direkt aus dem Installationsordner laden (Variante 2 oder 3), damit diese mitgefunden werden. |
| *09268 GCI CCN Cannot connect*                     | Treiber ist geladen, aber der Server ist nicht erreichbar: Host, Port, Firewall und laufenden SQLBase-Dienst prüfen.                      |
| Datei ist „blockiert“ (aus Internet/Mail kopiert)  | Rechtsklick auf die DLL → *Eigenschaften* → *Zulassen*.                                                                                   |

## Warum wird der Treiber nicht referenziert?

Eine feste Referenz würde bedeuten, dass jeder Build – auch die öffentliche CI – die proprietäre
DLL bräuchte. Stattdessen kompiliert das Projekt nur gegen die ADO.NET-Abstraktion
(`DbConnection`) und lädt den Treiber zur Laufzeit per Reflection. Details:
[architektur.md](architektur.md#treiber-zur-laufzeit-laden).
