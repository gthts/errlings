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
| X (halten) | X | sehen, was der andere sieht: sein Ausschnitt, Werkzeug und Tafeln |
| Y | Y, Tab | zum nächsten untätigen oder abgelenkten Errling springen |
| T5 (Systemtaste) | Esc | Pause |

## Werkzeuge

| Werkzeug | Trigger |
|---|---|
| Hand | Errling halten und beim Loslassen absetzen; freie Fläche ziehen = Karte verschieben; Gebäude antippen = Menü |
| Zeigefinger | kitzeln |
| Faust | drohen |
| Bauplan | Menü öffnen, Gebäude wählen, Platz antippen |
| Lieferfaden | Quelle antippen, dann Ziel |
| Lupe | zeigen = Steckbrief, Trigger hält ihn fest |

## Zu zweit

- Das Werkzeug des anderen schwebt halbdurchsichtig an der Stelle, auf die er zeigt.
- X halten zeigt seinen Blick; seine Tafeln drehen sich dabei zum eigenen Kopf. Solange bewirkt man selbst nichts.

## Tutorial-Tafeln

- Eine neue Tafel hat 3,5 s lang einen orangen Rahmen, der ab Mitte oben im Uhrzeigersinn abläuft. Bis er weg ist,
  wirkt nichts außer der Systemtaste, und am Zeiger hängt ein Halteverbotsschild.
- Zwei Spielersymbole: gemeinsame Aufgabe, einer von beiden macht es. „(jeder)“: beide nacheinander.

## Bei echten Brillen

- Verliert die Wand die Verfolgung, bleibt der Zeiger stehen, bis sie wieder gesehen wird.
- Kommt der Ton in der falschen Brille an: Pause → „Ton der Brillen tauschen“ (nur bei zwei Brillen, wird gemerkt).
- Beim XE-Brett liegt der Blickpunkt in der Mitte der Fläche, nicht im Ursprung des Bretts.

## Menüs und Schilder

Im Systemmenü (Pause) stellt der Regler „Musik“ die Hintergrundmusik ein: auf der Schiene Trigger halten und
ziehen. Der Wert wird gemerkt.

- Start: **Tutorial** (Untermenü mit vier Teilen), **Einmal-Spiel** (Untermenü mit Karte, Gegner, Neue Landschaft, Los geht's, Zurück), **Beenden**.
- Beenden und „Partie abbrechen“ fragen nach; riskante Einträge stehen mit Abstand.
- Alle Schilder neigen sich zur Brille. Bestände, Meldungen und die Tutorial-Tafel liegen am Brettrand auf der
  Seite, an der man steht.
- Der Stick-Modus schwebt als Symbol hoch über der hinteren rechten Brettecke (vom Spieler aus): vier Pfeile = Verschieben,
  Kreispfeil mit Lupe = Drehen und Zoomen.
- Ortsgebundene Schilder (Gebäude, Bestände, Zeigerhinweis, Lupe) sind durchscheinend.

Folgenreiche Menüeinträge (bauen, aufwerten, abreißen, Lieferfaden lösen) führt erst 1 Sekunde gehaltener Trigger
aus; ein grüner Balken füllt sich. Solche Einträge tragen links das Halte-Symbol (`IconKind.Hold`). Abrutschen oder Loslassen bricht ab (`MenuEntry.Hold`).

## Nach dem Tutorial zu zweit

Wer zuerst fertig ist, schaut von selbst beim anderen zu. X halten zeigt dann das eigene Dorf.

## Halten

- Faust: antippen (bis 0,6 s) droht einem beim Loslassen, 1 s halten droht allen im Umkreis. Murren, Faustzeichen
  und Ducken zeigen, dass es gewirkt hat. Finger und Faust verzeihen 0,35 s, wenn der Zeiger beim Abziehen wegruckt.
- Raufmarke: setzen und entfernen mit 1 s Halten; einen Errling zum Mitgehen antippen geht sofort.
