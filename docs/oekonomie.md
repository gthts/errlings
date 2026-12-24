# Wirtschaft: Auswertung von 100 Partien (Stand Prototyp 33)

Wiederholen: `tools\test.ps1 oekonomie` (etwa 15 s). 100 Partien Computer gegen Computer, alle Paarungen der
Schwierigkeiten, Karten klein und mittel, gemessen je Volk und Minute. Mittlere Dauer 43 min (27–60).

**Grenze der Aussage:** Gemessen ist, wie der Computer spielt. Er baut nie Lagerhaus, Holzstapel oder
Fischerhütte; zu Räucherfisch und zu weiteren Lagern sagen die Zahlen deshalb nichts.

## Überhänge

| Ware | Befund |
|---|---|
| Korn | ab etwa Minute 11 in über 90 % der Zeit am Limit; Felder stehen mit vollem Ausgang (81–96 %) |
| Gold | wächst nach Minute 20 an (Median 26, 90-%-Wert bis 71) und wird kaum ausgegeben |

Ursache Korn: Eine Bäckerei nimmt 7,5 Korn je Minute, ein Feld mit einem Bauern liefert etwa 6,7. Der Computer baut
2 bis 5 Felder, weil er nur auf den Essensvorrat schaut, und Korn zählt nicht als Essen.

Stamm, Brett und Stein liegen selten am Limit (höchstens 11 % der Zeit).

## Flaschenhälse

| Zeit | Befund |
|---|---|
| Minute 1–5 | Stamm und Brett: Sägewerk ohne Stamm 33 %, Baustelle wartet auf Brett 30 %, auf Stamm 29 % |
| Minute 6–10 | Sägewerk ohne Stamm noch 22 % |
| ab Minute 45 | In 33 % der Minuten nichts zu essen, obwohl Korn daliegt: Bäckerei ohne Bäcker (61 %), kein Bote (43 %) |

Der späte Hunger fällt in die Kriegsphase; vermutlich zieht der Computer Bäcker und Boten ab (nicht nachgewiesen).

## Mögliche Schritte (nicht umgesetzt)

1. Feld langsamer (18 → 30 s je Ernte) oder Bäckerei schneller.
2. Lagerhaus mit Grenze je Ware, damit Korn nicht den ganzen Platz belegen kann (betrifft menschliche Spieler).
3. Gold eine zweite Verwendung geben.
4. Computer: Felder nach Bedarf der Bäckerei bauen; Bäcker und Boten nie abziehen.
