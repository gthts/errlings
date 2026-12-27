# Errlings – Entwicklung

Kooperatives Wusel-Aufbauspiel für Tilt Five (1–2 Brillen und Wands). Zwei Spieler führen gemeinsam ein Volk
knuddeliger, ziemlich zerstreuter Errlinge und vertreiben das rote Nachbarvolk, das der Computer führt.

## Starten

`releases\release-<x.y.z>\Errlings.exe`. Ohne Brille läuft das Spiel mit Maus und Tastatur im Fenster.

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

- [Architektur](architektur.md)
- [Spielregeln und Balancing](spielregeln.md)
- [Steuerung](steuerung.md)
- [Datenformate](datenformate.md)
- [Schnittstellen](schnittstellen.md)
- [Stand, offene Punkte und Fragen](stand.md)

## Veröffentlichen (GitHub: gthts/errlings)

Nach Bau, Selbsttest, Commit und Tag `release-x.y.z`: `powershell -ExecutionPolicy Bypass -File tools\veroeffentlichen.ps1`.
Das Skript baut Portable-ZIP und Installer (`werkzeuge\innosetup`), schiebt `main` samt Tag hoch und legt das
GitHub-Release an (`werkzeuge\gh`, angemeldet mit `gh auth login`). Die Download-Dateien tragen die Version im Namen
(`Errlings-x.y.z-Setup.exe`, `Errlings-x.y.z-portable.zip`); danach trägt das Skript die neuen Links in die Startseite
ein, committet `README.md` und schiebt erneut hoch. Commits tragen die Dummy-Adresse `dummy@example.com`.
