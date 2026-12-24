# Datenformate

## Partie-Einstellungen (`MatchSettings`)

`Size` (Klein 40², Mittel 56², Groß 72² Felder), `Difficulty`, `Seed`, `StartErrlings` (7). Gleiche Werte ergeben
dieselbe Landschaft.

## Koordinaten

Karte: `Vec2(x, y)` in Feldern, x nach Osten, y nach Norden. Unity: `(x, Höhe, y)`, 1 Feld = 1 Einheit.
`Cell` = ganzzahliges Feld. Gebäude: `Origin` = linke untere Ecke, `Size`×`Size` Felder, Tür an der Südseite.

## Feld (`Tile`)

`Terrain` (Water, Sand, Grass, Meadow, Hill), `Height`, `Node` (Baum/Fels), `Building`.
Baum: 4 Stämme, wächst danach in 240 s aus dem Stumpf nach. Fels: 30 Steine, dann weg.

## Gebäudetyp (`BuildingType`)

`Kind, Name, Description, Size, Cost, BuildSeconds (bei einem Bauarbeiter), MaxBuilders, MaxWorkers, Health,
Beds, Recipe{Inputs, Output, Amount, Seconds}, InputCapacity, OutputCapacity, StorageCapacity, Accepts, Walkable,
Buildable, RequiredTownHallLevel, RequiredBuilding, PerGoodCapacity (Grenze je Ware), Supplies (Verbrauchsvorrat),
RepairBase (sonst Cost)`

## Gebäudezustand (`Building`)

`Progress 0..1`, `Materials` (Baustelle und Reparatur), `Inputs` (Rohstoffe und Verbrauchsvorrat), `Shots` (Turm), `Outputs`, `Stored` (Lager), `Incoming` (von Boten zugesagt),
`Production` (-1 = keiner), `DeliveryTarget`, `StuckSeconds`, `Problem`.

## Meldungen (`SimEvent`)

`Kind, Position, Target, Faction (-1 = keins), SubjectId`. Werden je Bild aus `Simulation.Events` entnommen.

## Volk

0 = Spieler (blaue Halstücher), 1 = Computer (rot). Je Errling: `PaidSeconds` (Sold), `RationSeconds` (Proviant).

Einen Spielstand auf Platte gibt es noch nicht.

## Text mit Symbolen

Alle Anzeigen laufen über `View/IconText`: `{Name}` im Text wird zum Symbol `IconKind.Name`, z. B.
`"4 {Log}  2 {Stone}"`. Waren: `IconText.Of(Good)`. Symbole: Log, Plank, Stone, Grain, Bread, Fish, Smoked,
Gold, Food (Essen), Person (Errlinge), Idle (ohne Arbeit), StickPan, StickTurn, Store (Lagerplatz). Die Übersicht (B) zeigt die Zeichenerklärung.
