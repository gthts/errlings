# Errlings

Kooperatives Wusel-Aufbauspiel für Tilt Five (1–2 Brillen und Wands). Zwei Spieler führen gemeinsam ein Volk
knuddeliger, ziemlich zerstreuter Errlinge und vertreiben das rote Nachbarvolk, das der Computer führt.

## Starten

`releases\<neuester Prototyp>\Errlings.exe`. Ohne Brille läuft das Spiel mit Maus und Tastatur im Fenster.

| Schalter | Wirkung |
|---|---|
| `-stumm` | kein Ton |
| `-ohnebrille` | Tilt Five nicht ansprechen |
| `-selftest <Ordner>` | automatischer Durchlauf mit Bildern (stumm, ohne Brille) |

## Entwickeln

| Befehl | Zweck |
|---|---|
| `powershell -ExecutionPolicy Bypass -File tools\test.ps1` | Tests der Simulation (ohne Unity, Sekunden) |
| `... tools\test.ps1 balance [-v]` | 18 Partien Computer gegen Computer |
| `... tools\build.ps1 -Name dev -Test` | Unity-Build nach `releases\dev` und Selbsttest |

Voraussetzungen: Unity 6000.7.1f1, Tilt-Five-Treiber 1.4.x, .NET-8-Laufzeit, `..\werkzeuge\roslyn`.

## Dokumentation

- [Architektur](docs/architektur.md)
- [Spielregeln und Balancing](docs/spielregeln.md)
- [Steuerung](docs/steuerung.md)
- [Datenformate](docs/datenformate.md)
- [Schnittstellen](docs/schnittstellen.md)
- [Stand, offene Punkte und Fragen](docs/stand.md)
