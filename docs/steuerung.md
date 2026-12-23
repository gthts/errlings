# Steuerung

| Wand | Maus/Tastatur | Wirkung |
|---|---|---|
| Zielen | Maus | Zeiger |
| Trigger | linke Taste | Werkzeug benutzen / Eintrag wählen |
| Stick | W A S D | Karte verschieben (aus Sicht des Spielers) |
| Stick drücken (Taste 3) | F, mittlere Taste | umschalten: links/rechts drehen, hoch/runter zoomen |
| 1 / 2 | 1 / 2, Q / E | durch die Werkzeuge blättern; nach 2 s Ruhe oder mit Trigger gilt das mittlere |
| (—) | Mausrad | näher / weiter |
| A | rechte Taste, Leertaste | abbrechen, schließen |
| B | B | Übersicht „Unser Volk“ |
| X | X, Tab | zum nächsten untätigen oder abgelenkten Errling springen |
| Y oder T5 | Esc | Pause |

## Werkzeuge

| Werkzeug | Trigger |
|---|---|
| Hand | Errling halten und beim Loslassen absetzen; freie Fläche ziehen = Karte verschieben; Gebäude antippen = Menü |
| Zeigefinger | kitzeln |
| Faust | drohen |
| Bauplan | Menü öffnen, Gebäude wählen, Platz antippen |
| Lieferfaden | Quelle antippen, dann Ziel |
| Lupe | zeigen = Steckbrief, Trigger hält ihn fest |

## Bei echten Brillen

- Verliert die Wand die Verfolgung, bleibt der Zeiger stehen, bis sie wieder gesehen wird.
- Kommt der Ton in der falschen Brille an: Pause → „Ton der Brillen tauschen“ (nur bei zwei Brillen, wird gemerkt).
- Beim XE-Brett liegt der Blickpunkt in der Mitte der Fläche, nicht im Ursprung des Bretts.

## Menüs und Schilder

- Start: **Tutorial** (Untermenü mit drei Teilen), **Einmal-Spiel** (Untermenü mit Karte, Gegner, Neue Landschaft, Los geht's, Zurück), **Beenden**.
- Beenden und „Partie abbrechen“ fragen nach; riskante Einträge stehen mit Abstand.
- Alle Schilder neigen sich zur Brille. Bestände, Meldungen und die Tutorial-Tafel liegen am Brettrand auf der
  Seite, an der man steht.
- Der Stick-Modus schwebt als Symbol hoch über der hinteren rechten Brettecke (vom Spieler aus): vier Pfeile = Verschieben,
  Kreispfeil mit Lupe = Drehen und Zoomen.
- Ortsgebundene Schilder (Gebäude, Bestände, Zeigerhinweis, Lupe) sind durchscheinend.

Folgenreiche Menüeinträge (bauen, aufwerten, abreißen, Lieferfaden lösen) führt erst 2 Sekunden gehaltener Trigger
aus; ein grüner Balken füllt sich. Abrutschen oder Loslassen bricht ab (`MenuEntry.Hold`).
