# Sicherheit

## Unterstützte Versionen

Sicherheitskorrekturen gibt es für die jeweils neueste veröffentlichte Version.

## Sicherheitslücke melden

Bitte melde Sicherheitslücken **nicht** als öffentliches Issue, sondern vertraulich über
[GitHub Security Advisories](https://github.com/willKroeker/gupta-sqlbase-browser/security/advisories/new).

Bitte beschreibe die Lücke, die betroffene Version und – falls möglich – wie sie sich
nachstellen lässt. Du erhältst in der Regel innerhalb einer Woche eine Rückmeldung.

## Einordnung

Der SQLBase Browser ist ein Werkzeug für Personen, die ohnehin Zugangsdaten zur Datenbank
besitzen; er führt bewusst beliebiges SQL aus. Der Nur-lesend-Modus schützt vor Versehen, ist aber
keine Sicherheitsgrenze. Für Lesezugriffe sollte ein Datenbankbenutzer mit reinen Leserechten
verwendet werden.
