# Spielregeln und Balancing

## Ziel

Das gegnerische Volk vertreiben: keine Errlinge mehr. Verlassene Häuser verfallen nach 10 s.

## Arbeit zuweisen (Errling absetzen)

| Ort | Auftrag |
|---|---|
| Baum | Holz hacken, Stämme ins nächste Lager |
| Felsen | Steine klopfen |
| Wasser | angeln, Fang zur Fischerhütte, sonst ins Lager |
| Baustelle | bauen (braucht geliefertes Material) |
| Feld, Sägewerk, Bäckerei, Fischerhütte | dort arbeiten |
| rechte Seite eines Hauses mit fertiger Ware | Bote für dieses Haus |
| Rathaus, Lagerhaus, Holzstapel | Bote: holt und bringt, was fehlt |
| Raufschule | wird zum Raufbold (30 s, kostet 3 Bretter + 2 Brot) |
| beschädigtes eigenes Haus | reparieren |
| Hafen | führt Karawanen (8 Waren gegen Gold) |
| nahe beim Gegner | raufen |

## Warenkreislauf

Baum → Stamm → Sägewerk → Bretter. Feld → Korn → Bäckerei → Brot (auf braunem Hügelboden bringt ein Feld nur die Hälfte).
Hasen-Kängurus fressen auf offenen Feldern mit (ab drei keine Ernte); dagegen helfen ein Zaun (6 Bretter) oder ein
Raufbold als Feldwache. Wasser → Fisch → Fischerhütte → Räucherfisch.
Fels → Stein. Hafen: Waren → Gold. Essen wird beim Heimgehen aus den Vorräten genommen.

**Boten** schließen den Kreislauf: Sie versorgen zuerst Baustellen, dann Werkstätten, und räumen volle Ausgänge ins
Lager. Ein **Lieferfaden** legt für ein Gebäude fest, wohin seine Waren gehen.

## Kriegswirtschaft (ab Prototyp 21)

Alle Zahlen stehen in `Balance`, `TrainJob.Cost` und `BuildingCatalog`.

| Verbraucher | Kosten |
|---|---|
| Ausbildung zum Raufbold | 3 Bretter, 2 Brot; Boten beliefern die Raufschule (Vorrat 6 Bretter, 4 Brot) |
| Sold | 1 Gold je Raufbold und Spieltag (300 s); ohne Gold wird er wieder ein gewöhnlicher Errling |
| Proviant | 1 Essen beim Einsatz an einer Raufmarke, reicht 180 s; ohne halbe Kraft |
| Turmmunition | 1 Stein = 2 Würfe; der Turm hält 6 Steine vorrätig |
| Reparatur | ab unter 90 % Lebenspunkten: halbe Baukosten, anteilig zum Schaden (Rathaus: 10 Bretter, 10 Steine als Basis) |
| Nachwuchs | 3 Essen je Kind |

Repariert wird, wenn das Material da ist und das Haus seit 8 s nicht getroffen wurde.

## Gebäude

Siehe `BuildingCatalog` (Kosten, Bauzeit, Plätze). Freischaltung: Bäckerei braucht ein Sägewerk; Raufschule und
Wachturm brauchen Rathaus Stufe 2 (8 Bretter, 6 Steine, 6 Gold, also Hafen).

## Errlinge

- **Wesen** (je Errling eines): tierlieb, verrückt nach Tratsch, schreckhaft, verträumt, fleißig, Schlafmütze,
  Frühaufsteher, Naschkatze, kitzlig, sensibel.
- **Laune** 0–100 bestimmt das Arbeitstempo (60–120 %). Die **Frisur** zeigt sie: aufrecht und grün = gut,
  gelb = schlecht.
- **Müde** nach 8 Spielstunden (1 h = 25 s): heimgehen, essen, 3,5 h schlafen. Ausgeschlafen und gut gelaunt
  kehren sie meist zur Arbeit zurück.
- **Langeweile** nach 4 h gleicher Arbeit kostet Laune; Auftrag wechseln hilft.
- **Ablenkungen**: Tratsch (mit Gerücht als Nachwirkung), Storch/Schmetterling, Tagträume, Schreck.
- **Stupsen**: Laune +12 (kitzlig +22), holt aus Ablenkungen zurück. Öfter als alle 20 s nervt. Weckt Schläfer.
- **Drohen**: 120 s lang +40 % Tempo und keine Ablenkung, Laune −10 (sensibel −20); Schreckhafte nebenan fliehen.
  Wer nichts zu tun hat oder davongelaufen ist, geht zurück an seine letzte Arbeit (falls es sie noch gibt); ein
  Bedrohter läuft auch nicht aus klemmenden Häusern davon. Die dritte Drohung binnen 5 Minuten schlägt ihn für 60 s
  in die Flucht (nach der zweiten zittert er). Trigger 1 s halten: droht allen im Umkreis von 2,5 Feldern.
- **Wecken** kostet Laune und lässt sie müde.
- **Schlafplätze**: Jeder geht zum nächsten Haus mit freiem Bett und legt sich an ein eigenes Plätzchen davor.
  Zu Spielbeginn sind alle unterschiedlich ausgeschlafen, damit nicht das ganze Volk auf einmal ausfällt.
- **Nachwuchs**: freies Bett in einem Wohnhaus, Essensvorrat (Volk + 3), Laune über 50; das Kind verbraucht 3 Essen.

## Klemmer

Fehlt Material oder ist der Ausgang voll: ab 60 s Gewitterwolke, ab 120 s sinkt die Laune der Arbeiter,
ab 180 s laufen sie davon.

## Kampf

Jeder kann raufen; Raufbolde (Kochtopf-Helm) richten fast das Vierfache an und wehren sich von selbst.
Wachtürme werfen Matsch. Besiegte Errlinge laufen davon.

## Schwierigkeit

Der Computer nutzt dieselben Befehle wie die Spieler und unterscheidet sich nur in Tempo und Angriffslust.

| | denkt alle | früheste Attacke | Angriffstrupp | Raufbolde bis |
|---|---|---|---|---|
| Leicht | 12 s | 35 min | 3 | 3 |
| Mittel | 3,5 s | 18 min | 6 | 8 |
| Schwer | 1,8 s (2 Handlungen) | 17 min | 8 | 12 |

Wie ein Spieler holt er gewöhnliche Errlinge zur Fahne (zwei bleiben daheim), wenn der Gegner kein Haus mehr
hat oder die Partie doppelt so lange wie seine Schonzeit dauert. Ohne gegnerische Häuser verfolgt er die
übrigen Errlinge, ohne Pause und Mindeststärke.

Leicht bricht jeden Überfall 40 s nach der Ankunft ab und ruft nie das ganze Volk zur Fahne. Raufende Gegner
tragen gekreuzte rote Schwerter über dem Kopf, die auch durch Bäume scheinen.

## Lieferfäden und Tutorial-Haken (ab Prototyp 25)

Ein Faden ist **grau**, wenn er nichts bewirken kann: Das Ziel braucht keine der Waren, die die Quelle hergeben
kann, oder sein Lager ist voll. Entfernen über „Lieferfaden lösen“ im Menü des Quellgebäudes. Teil 2 übt: falsch
spannen (Sägewerk → Bäckerei), lösen, richtig spannen (→ Lagerhaus).

Eine erledigte Tutorial-Aufgabe bleibt mit grünem Haken stehen, bis jemand „Weiter“ drückt.

## Gemeinsam oder gegeneinander (ab Prototyp 24)

Im Einmal-Spiel wählbar. **Zusammen gegen den Computer:** beide führen das blaue Volk. **Gegeneinander** (braucht
zwei Brillen): Spieler 1 führt Blau, Spieler 2 Rot, kein Computer. Man sieht weder Zeiger noch Blick des anderen;
Untätigen-Zeichen, Klagen, Lager- und Baustellenschilder, Gewitterwolken, Raufmarken, Lieferfäden, Meldungen
und Wegweiser sieht nur der Besitzer. Lupe auf fremde Errlinge und Häuser zeigt nur Grundangaben.

**Tutorial zu zweit:** Jeder hat sein eigenes Dorf und seinen eigenen Fortschritt. Die erste Tafel stellt X vor
(durch die Augen des anderen sehen, samt Zeiger). Wer fertig ist, spielt weiter und kann helfen; sind beide
fertig, geht es zum Start.

## Rückmeldungen (ab Prototyp 23)

| Ereignis | Sichtbar | Hörbar |
|---|---|---|
| Angriff auf eigene Häuser | Meldung; rote Fahne am Ort, außerhalb des Ausschnitts Pfeil am Rand | Horn |
| Haus zerstört, Errling vertrieben, Arbeiter davongelaufen | Meldung, Ausrufezeichen/Pfeil | Warnton |
| Errling getroffen | Zucken, Staub | Klatschen |
| Aktion abgelehnt | Verbotszeichen an der Stelle | Fehlerton |
| Sold wird knapp (60 s vorher, Kasse leer) / bleibt aus | Meldung, Goldpfeil / Faust | absteigende Töne |
| Lager für eine Ware voll | „voll: Symbol“ am Lagerschild | |
| Lager/Proviant/Karawane hakt | Symbol über dem Errling | |
| Lieferung, Werkstück fertig | aufsteigendes Warensymbol | leises Pling |
| Ausbildung, Reparatur, Hunger | Symbol bzw. Staub | eigener Ton |
| Gewitterwolke | Wolke | Grollen alle 12–18 s |
| Morgengrauen | Uhr, Helligkeit | kurze Tonfolge |

## Messwerte (Computer gegen Computer, Stand Prototyp 21)

Partien dauern 27–46 Minuten; der stärkere Grad gewann 12 von 12. Ein Volk braucht etwa 5–10 Eingriffe je Minute.

## Tutorial

drei Teile (`Play/Tutorial.cs`): Bedienung, dann der Kreislauf Holz/Stein → Feld → Sägewerk → Bäckerei → Brot,
dann Kitzeln, Drohen und Erklärungen zu Schlaf, Gewitterwolke, Hafen und Kampf. Jeder Schritt lässt sich
überspringen. Feste kleine Karte, der Gegner tut nichts, und im ruhigen Modus (`MatchSettings.Calm`) wird
niemand müde, lässt sich ablenken oder läuft davon.

## Tutorial

| Teil | Start | Inhalt |
|---|---|---|
| 1 Grundlagen | leeres Dorf | Bedienung, Lupe (5 s auf einen Errling), Holz bis Brot, Kitzeln, Drohen |
| 2 Handel und Engpässe | fertiges Dorf mit zwei Gewitterwolken, kein Bote | Engpässe lesen und beheben, Lieferfaden, Fisch, Holzstapel, Wohnraum, Karawane, Rathaus |
| 3 Streit und Türme | gut versorgtes Dorf, Rathaus Stufe 2 | Raufschule, Raufbolde, Wachturm, Angriff dreier Roter, ein Haus einreißen |

In allen Teilen gilt „ruhig“ (niemand wird müde oder läuft davon), der Gegner-Computer ist aus.

## Lagerplatz

Rathaus 150 (je Ware höchstens 40), Lagerhaus 120 (keine Stämme, je Ware höchstens 40), Holzstapel 40 (nur Stämme), jeweils über alle
Waren zusammen.
Ist alles voll, warten Sammler und Boten. Angezeigt wird `Kiste belegt/Platz` an jedem eigenen Lager und in
der Bestandsanzeige; Werkstätten zeigen ihre Stapel als `Anzahl/Grenze`.

Zu zweit muss jeder die Bedienschritte selbst ausführen (Stick, Greifen, Werkzeuge, Lupe, Finger, Faust,
Lieferfaden); Bauaufgaben zählen gemeinsam.

Ein wippendes rotes X steht über eigenen Baustellen ohne Bauleute und Werkstätten ohne Arbeiter.
Die Zahl der Boten zeigen Rathaus-/Lagertafel und „Unser Volk“. Tutorial-Teil 4 erklärt Launen, Ablenkungen und
den Tageslauf (`Scenario.Homestead`, `Tutorial.Launen.cs`).

## Tag und Nacht

Ein Tag dauert 12 Spielstunden (5 Minuten): Dämmerung ab Stunde 7,5, Nacht von 8,5 bis 11, dann Morgen
(`Sim/Core/DayCycle.cs`). Nachts geht schlafen, wer mindestens 4 Stunden gearbeitet hat. Die Uhr über der linken
hinteren Brettecke zeigt Sonne bzw. Mond. Die Färbung setzt der globale Shaderwert `_Night`.

## Raufen und Türme (ab Prototyp 16)

- **Reichweite:** Eine Raufmarke geht nur bis 12 Felder, ein Bauplan nur bis 10 Felder von einem fertigen eigenen
  Haus (`Balance.FlagReach`, `Balance.BuildReach`). Zum Gegner muss man sich vorarbeiten.
- **Raufmarke** (Werkzeug Fahne, höchstens 3 je Volk): Raufbolde laufen hin und raufen oder reißen Häuser im Umkreis
  von 4 Feldern ein; Entfernen mit demselben Werkzeug, dann kehren sie zur alten Arbeit zurück. Ein Volk ohne jeden
  Raufbold schickt bis zu vier gewöhnliche Errlinge. Schläfer folgen erst, wenn man sie weckt.
- **Verstärkung:** mit dem Fahnen-Werkzeug auf einen eigenen Errling tippen, solange eine Marke steht. Die eigene
  Fahne ist grün, die des Gegners rot.
- Näher als 6 Felder an gegnerischen Häusern kann niemand abgesetzt werden. Absetzen löst keinen Kampf mehr aus.
- **Wachturm:** wirft nur mit Wache (1 Platz); ein Raufbold wirft doppelt so schnell. Die Wache ist oben unerreichbar.
- Angegriffene Schläfer wachen auf (schlecht gelaunt).
- Solange `MatchSettings.Calm` gilt (Tutorial bis zum „Feierabend“ in Teil 4), steht die Tagesuhr.
- **Wecken** hält 40 Sekunden vor, dann darf der Geweckte wieder ins Bett.
- **Nachtangriff** (nur „Schwer“): nach der Schonzeit, wenn wache gegnerische Raufbolde plus dreifach gezählte
  Turmwachen höchstens halb so viele sind wie die eigene Truppe; die weckt der Gegner dafür einzeln.

## Tutorial Teil 4: Stupsen und Drohen

Nach „Trübsal“ folgen Gegenüberstellung, „Zurück ans Werk“, „Alle auf einmal“, „Zu viel des Guten“, „Wieder gut
machen“ und „Merkt euch“ (`Tutorial.StrictAndKind`).

## Kräftebalken und Geheimnisse

Unter der Warenleiste vergleicht ein Balken grob beide Völker (blau links, rot rechts): Errling 1, fertiges Gebäude
ohne Hafen 2, Raufbold zusätzlich 3. Im Tutorial fehlt er. Schilder über Gebäuden sieht nur der Besitzer.

## Warnungen

Weniger Portionen als Errlinge: Die Essenszahl wird rot, dazu einmal „Das Essen wird knapp!“. Baustelle 60 s ohne
neues Material: einmal „Baustelle … steht still. Es fehlt: …“ (höchstens eine je Minute). Nicht im Tutorial.
