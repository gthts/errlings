# Schnittstellen

## Befehle (`ICommand.Execute(Simulation) : bool`, über `Simulation.Execute`)

| Befehl | Wirkung |
|---|---|
| `PickUpErrling(volk, hand, id)` | in die Hand nehmen (weckt Schläfer) |
| `DropErrling(volk, id, ort)` | absetzen; `DropRules.Evaluate` wählt den Job |
| `PokeErrling(volk, id)` / `ThreatenErrling(volk, id)` | stupsen / drohen |
| `PlaceBuilding(volk, art, origin)` / `DemolishBuilding(volk, id)` | planen / abreißen |
| `SetDeliveryRoute(volk, von, nach)` | Lieferfaden, `nach = 0` löst |
| `UpgradeTownHall(volk)` | Rathaus Stufe 2 |

`DropRules.Evaluate(sim, errling, ort) → DropChoice{Allowed, Job, Stand, Hint}` dient auch der Vorschau am Zeiger.

## Eingabe (`IPlayerInput.Read() : WandState`)

`Connected, Aim (Ray in Welt), Trigger 0..1, Stick, Wheel (nur Maus), Held (Buttons-Flags, darunter ToolPrevious, ToolNext, StickPress)`. Umsetzungen: Wand (`TiltFiveRig`),
`MouseInput`, `SelfTest.ScriptedInput`.

## Spielablauf → Spieler (`IPlayHost`)

`Sim, World, Sound, Playing, GamePanel(spieler), LessonPanel(spieler), PanelRevision, TogglePause(), Reading,
ReadingLeft`. `Reading` sperrt alle Handlungen der Spieler (neue Tutorialtafel).

## Spieler → Mitspieler

`PlayerController.Mate`: Jeder zeichnet in seiner eigenen Ebene den Zeiger des anderen. Während `Peeking` gilt
dessen Ausschnitt (`Shown`), und `Mirror` bildet dessen Tafeln, Hinweise und Baupläne ab, zum eigenen Kopf gedreht.

## Wegweiser und Meldungen

`IPlayHost.Alerts`: höchstens drei `Alert { Icon, At, Left }`, von `GameApp` aus `SimEvent`s gefüllt, jeder Spieler
zeichnet sie selbst. `SoundDirector.Requested` meldet jedes angeforderte Geräusch (Selbsttest, auch stumm).
`SimEvent.Detail`: Ware (`Delivered`) bzw. Gebäudeart + 1 (`BuildingDestroyed` durch Schaden, `Deserted`).

## Tilt Five

`TiltFiveRig`: `Connected(i)`, `Head(i)`, `Input(i)`, `ApplyView(i, mitte, breite, drehung)`.
Die Brettskalierung wird gemessen (`GameBoard.TransformPoint`) statt angenommen.
