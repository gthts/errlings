# Architektur

## Schichten

```
Editor/   Build-Skript
Play/     Spielablauf, Spieler (Werkzeuge, Tafeln), Ratgeber (`Advisor`), Selbsttest
Logic/    Texte und Zählungen der Darstellung, ohne Unity          per Unittest geprüft
View/     Darstellung: Gelände, Modelle, Figuren, Symbole, Stil      liest Sim
Audio/    Klänge, Mischung je Brille                                 liest Sim-Meldungen
Platform/ Eingabe (Wand, Maus), Tilt-Five-Brillen
Sim/      Spielwelt und Regeln (eigene Assembly, noEngineReferences)
```

Alles unter `unity/Assets/Errlings/`. **Regel:** `Sim` kennt keine Unity-Typen; nur `Commands` ändern den Zustand
von außen; `View` und `Audio` lesen nur. Dadurch laufen Tests und Balancing ohne Editor.

## Sim (Namespace `Errlings.Sim`)

| Ordner | Inhalt |
|---|---|
| `Core` | `Simulation` (Takt 10 Hz, Fassade), `Balance` (Stellschrauben), `SimEvent`, `Rng`, `Vec2`/`Cell` |
| `World` | `GameMap`, `MapGenerator` (punktgespiegelt, faire Starts), `Pathfinder` (A*) |
| `Economy` | `Good`/`GoodsBag`, `BuildingType`+`BuildingCatalog`, `Building` |
| `Characters` | `Errling` (nur Zustand), `Trait`, `Feeling`, Namen |
| `Jobs` | `Job`-Hierarchie (was er tun soll), `Activity`-Hierarchie (was ihn davon abhält) |
| `Systems` | Weltregeln im Takt (`ISimSystem`): Raufen, Klemmer, Nachwuchs, Sold, Sieg, Wachturm; Laune je Errling, Tiere |
| `Commands` | `ICommand`-Klassen, `DropRules` |
| `AI` | `AiController`, `AiProfile` |

### Verhalten eines Errlings

Ein Errling hat genau einen `Job` und höchstens eine `Activity`. Läuft eine Activity (Schlaf, Tratsch, Panik …),
ruht der Job. Nach einer Ablenkung wird der Job meist vergessen (`IdleJob`); Stupsen oder Drohen **während** der
Ablenkung rettet ihn.

Jobs: `IdleJob`, `GatherJob` (`LumberJob`, `MineJob`, `FishJob`), `BuildingJob` (`BuildJob`, `WorkshopJob`,
`TrainJob`), `CarrierJob`, `CaravanJob`, `FightJob`.

Neuer Job: Unterklasse von `Job`, Zuordnung in `DropRules`, Werkzeug/Animation in `ErrlingView`.

## Takt je Bild

`GameApp.Update`: `AiController.Tick` → `Simulation.Advance` → Meldungen verteilen → beide `PlayerController`
(Eingabe → Befehle) → Brettlage je Brille → `WorldView` → `SoundDirector`.

## Aufteilung nach Verantwortungen

| Klasse | Eine Aufgabe |
|---|---|
| `PlayerController` | Eingabe eines Spielers lesen, Ansicht führen, Tafeln halten, an Werkzeug und Anzeigen weiterreichen |
| `Play/Tools/*` | je Werkzeug eine `PlayerTool`-Klasse; sie sehen den Spieler nur als `IToolUser` |
| `Play/Hud/*` | Werkzeugkarussell, Lupenkarte, Wegweiser, Ecksymbole, Anzeige des Mitspielers |
| `Logic/Descriptions`, `Logic/LookTracker` | Beschreibungstexte; wie lange hingesehen wird |
| `GameApp` | Takt, Kameras, Brillen, Partie beginnen |
| `GameMenus` | Start-, Einrichtungs-, Pause- und Endtafel (über `IGameFlow`) |
| `TutorialDirector` | ein oder zwei Übungsdörfer, spätes Dazukommen, Kapitelwechsel (über `ITutorialStage`) |
| `EventPresenter` | Simulationsmeldungen zu Symbolen, Tönen und Warnungen |

Neues Werkzeug: Wert in `Tool`, Symbol in `Tools.Icon`, Unterklasse von `PlayerTool`, ein Eintrag in der
Werkzeugtabelle des `PlayerController`. Neue Weltregel: Klasse mit `ISimSystem`, in `Simulation` einreihen.

## Darstellung

- Alle Netze und Symbole entstehen im Code (`Models`, `MeshBuilder`, `Icons`); keine Bilddateien.
- Handzeichen-Stil: Shader `Errlings/Sketch` (Stufenlicht, weltfeste Schraffur, Tuschekontur). Built-in-Pipeline,
  ohne Schatten, mit Instancing (vier Augenbilder bei zwei Brillen).
- Jeder Spieler hat eine Ebene (8 bzw. 9) für Zeiger und Tafeln; die andere Brille sieht sie nicht.
- Zoomen und Verschieben bewegt nicht die Welt, sondern das Spielbrett des Spielers (`TiltFiveRig.ApplyView`).

## Ton

Unity bedient nur ein Audiogerät. Jede Brille ist ein eigenes Windows-Gerät („Tilt F…“), deshalb mischt
`GlassesMixer` selbst über `winmm` (Verfahren aus Forest-Koop). `SoundBank` liefert alle Klänge: die meisten aus `Resources/Klang` (vom Nutzer im Player von `voice-magic`
ausgewählt; `tools/klaenge-uebernehmen.py` holt sie aus `audio-vergleich/neu`), dazu gerechnet `chop`, `click`,
`tick`, `coin`, `nope`, `stork` und das Gerangel. Dateiname = Klangname, bei Errling-Lauten mit Stimmlage
(`lift-0`).

Musik: Start, Lektionswahl und Einrichtung spielen `Resources/Musik/startbild.wav`, die Partie `music`, nachts
`music-nacht` (`SoundDirector.Track`, weich übergeblendet).

## Tilt-Five-SDK

`tools\sdk-einsetzen.ps1` holt alles nach `Assets/ThirdParty/` (nicht im Git): DLLs aus der Marbles-Demo des
Treibers, `Resources/pluginversion.txt` und die beiden SDK-Shader aus dem installierten `unitypackage`. Ohne
`pluginversion` bricht `TiltFiveManager2.Awake` ab und die Brillen bleiben dunkel. Das SDK 1.5-beta selbst wird vom
Treiber 1.4.2 abgewiesen.

## Schilder und Kopfposition

Die Kamera-Objekte, die man dem SDK übergibt, bewegen sich **nicht** mit dem Kopf. Die Kopfposition kommt aus
`Glasses.TryGetPose` (`TiltFiveRig.TryEye` → `PlayerController.Eye`); daran richten sich Tafeln und Kärtchen
(`Note`) aus. Gemeinsame Schilder in der Welt (`Billboard`) drehen sich je Kamera nach deren Sichtmatrix.

## Zeichenstil

- Boden: `TerrainView` erzeugt aus den Feldern eine weichgezeichnete Feldkarte (R Wasser, G Sand, B Wiese,
  A Hügel, 8 Bildpunkte je Feld). `Ground.shader` zieht daraus je Bildpunkt geschwungene Grenzen, Tuschestriche,
  Uferschaum, Wellen, Grasbüschel und Blüten. Die Spiellogik rechnet weiter in quadratischen Feldern.
- Modelle: `MeshBuilder` liefert gerundete, leicht krumme Quader, knubbelige Ellipsoide, gebogene Spitzen,
  wellige Tannensäume und Schindeldächer. `Sketch.shader` malt Stufenlicht mit fransigen Grenzen und Schraffur.
- Schilder: Neun-Teile-Kärtchen (`Sprites.Card`), damit der gezeichnete Rand überall gleich dick ist.

## Tutorial

`Play/Tutorial.cs` ist die Ablaufsteuerung (Schritte mit `Done`, `Enter`, `Keep`, `Skip`); die Lektionen stehen
in `Tutorial.Grundlagen.cs`, `Tutorial.Handel.cs`, `Tutorial.Streit.cs`. Die vorbereiteten Dörfer, der
Übungsangriff und der Vorposten sind reine Simulation: `Sim/World/Scenario.cs`.

## Stimmen und Bewegung

Errling-Laute haben drei Stimmlagen (`Errling.Id % 3`). Nur das Gerangel nutzt noch `Resources/Stimmen`, erzeugt mit
`tools/stimmen/bauen.ps1` aus der Windows-Stimme Hedda; vor einer Weitergabe des Spiels deren Nutzungsrecht klären
oder eigene Aufnahmen einsetzen. Gemeckert wird,
solange `Building.Jammed` gilt und jemand dort arbeiten will. Bäume wiegen sich im Shader (`_Sway`,
`Style.Foliage`), Fische sind reine Darstellung (`WorldView.UpdateFish`).

## Sprachen

Im Quelltext steht Deutsch, umschlossen von `Loc.T("…")` bzw. `Loc.F("… {0} …", wert)` (`Sim/Core/Loc.cs`). Der
deutsche Wortlaut ist der Schlüssel; Englisch und Koreanisch stehen in `Sim/Core/Loc.Texts.cs`. Gebäude- und
Warennamen übersetzen ihre Eigenschaften selbst. Ein neuer oder geänderter Text braucht einen Eintrag dort; der
Test „Jeder Text hat Englisch und Koreanisch“ meldet fehlende. Ein Text ohne `Loc.T` fällt dabei nicht auf.
