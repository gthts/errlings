# Stand, offene Punkte, Fragen

## Release 1.1.4

- Die große Karte ist gestrichen; zur Wahl stehen klein (40 Felder Kantenlänge) und mittel (56).

## Release 1.1.3

- Behoben: Die Tagesanzeige unter der Uhr behielt nach dem Sprachwechsel das alte Wort.

## Release 1.1.2

- Je 96 Namen statt 72: Zwei volle Völker haben zusammen 80 Errlinge.

## Release 1.1.1

- Zwei lebende Errlinge heißen nicht mehr gleich (vorher reiner Zufall aus 40 Namen).
- Eigene Namen für Englisch und Koreanisch, je 72 (`Sim/Characters/Names.cs`). Beim Sprachwechsel heißt derselbe
  Errling entsprechend anders.

## Release 1.1.0

- Hauptmenü: Wegweiser neben „Tutorial“, Insel mit Fahne neben „Einmal-Spiel“ (vorher Finger und Hand).
- Sprache im Hauptmenü umstellbar: Deutsch, Englisch, Koreanisch; wird gemerkt. „Errlings“
  bleiben, ebenso Meldungen ins Protokoll.
- Die Übersetzungen hat noch niemand gegengelesen, der die Sprache als Muttersprache spricht.

## Release 1.0.0

Ab hier heißen die Bauten Release (`releases/release-x.y.z`, git-Tag gleichen Namens), vorher Prototyp. Im
Regelfall zählt die letzte Stelle; nach einem neuen Bau werden die alten Ordner gelöscht.

- Vorgaben für ein Einmal-Spiel: Karte klein, Gegner leicht, gemeinsam (vorher mittel, mittel).

## Prototyp 56

- Raufmarken gehen nur bis 12 Felder von einem fertigen eigenen Haus, Baupläne nur bis 10 Felder. Schemen und
  Baustellen reichen nicht weiter. Zum Gegner muss man sich mit Vorposten vorarbeiten; der Computer tut das mit
  Holzstapeln.
- Systemmenü: „Zurück zum Start“ heißt jetzt „Partie abbrechen“.
- Systemmenü: Regler „Musik“ (Trigger halten und ziehen), wird gemerkt; Mitte = bisherige Lautstärke.
- Computer gegen Computer endet seltener innerhalb einer Stunde (14 von 18 statt 17).
- Nicht in der Brille geprüft. Die Reichweite wird nicht auf der Karte angezeigt, nur am Zeiger gemeldet.

## Prototyp 55

- Drohen ist zu merken: Murren beim Spieler (auch aus der Ferne), Faust über dem Kopf, der Errling duckt sich.
  Zittert er, sagt es eine Meldung: Noch eine Drohung, und er läuft weg.
- Ein Druck mit der Faust zählt jetzt bis 0,6 s als Drohen (vorher 0,3 s, längere verpufften stumm).
- Kitzeln und Drohen treffen auch, wenn der Zeiger beim Abziehen leicht wegruckt (0,35 s Nachsicht).
- Das eigene Kitzeln kichert immer hörbar, das Herz ist größer.

## Prototyp 54

- Wer einem Tier nachläuft, bleibt am Ufer stehen statt übers Wasser zu laufen.
- Zurückgestupste Sammler gehen erst wieder an ihren Platz, bevor sie weiterarbeiten (Angel nicht mehr an Land).

## Prototyp 53

- Weicherer Platscher (der vorige knallte beim Angeln), an allen drei Stellen etwa halb so laut.

## Prototyp 52

- Trockene, dumpfere Laute beim Hochheben und Loslassen (klangen im Spiel hohl). Zum Anhören; die vorige
  Fassung steht in Prototyp 51.

## Prototyp 51

- Fahnen setzen und entfernen braucht nur noch 1 s Halten statt 2.

## Prototyp 50

- Neue Klänge und Tagesmusik (vom Nutzer im Player ausgewählt), dazu Nachtmusik.
- Horn und Pop sind geteilt: Karawane / Angriffsalarm, Gebäude abgesetzt / Aufwachen.
- „oh-oh“, wenn eine neue Gewitterwolke entsteht (höchstens alle 20 s).
- Beim Alten bleiben `chop`, `click`, `tick`, `coin`, `nope`, `stork` und das Gerangel.
- Im Spiel noch nicht angehört.

## Prototyp 49

- Computer „leicht“: eine Aktion alle 12 s (vorher 7), erster Angriff nach 35 min (vorher 24), 3 Raufbolde
  (vorher 4), 8 min Pause (vorher 5). Der Überfall endet 40 s nach der Ankunft, und er ruft nie das ganze Volk
  zur Fahne.
- Über raufenden Gegnern schweben gekreuzte rote Schwerter, auch durch Bäume und Häuser sichtbar; gegeneinander
  über beiden Trupps (rot und blau).

## Prototyp 48

- Startbildschirm, Lektionswahl und Einrichtung haben eine eigene Tanzmusik (43 s, Schleife). Ab Spielbeginn
  läuft wieder die Spieluhr. Lautstärke und Übergang sind noch nicht angehört.

## Prototyp 47

Tutorial Teil 4 übt Stupsen gegen Drohen: Untätige mit der Faust zurückschicken, Gruppendrohung, dreimal drohen bis
zur Flucht, danach beruhigen, zum Schluss eine Merktafel.

## Prototyp 46

Drohen ausgebaut: wirkt 120 s, schickt Untätige zurück an ihre letzte Arbeit, dritte Drohung binnen 5 Minuten schlägt
in die Flucht, 1 s halten droht allen im Umkreis. Fahnen setzen und entfernen mit 2 s Halten. Beim Zaunbau sitzen
keine Kaningos mehr in der Falle.

## Prototyp 45

Unzufriedene erkennt man laut allen Texten am gelben Haar. „Krieg kostet“ nennt die Fahne nicht mehr vorab. Am Ende
des Raufen-Tutorials wird der Kräftebalken erklärt und gezeigt. Wer das Tutorial zu zweit beendet, schaut dem anderen
zu (X zeigt das eigene Dorf); ein abgelegter Controller bricht dessen Tutorial nicht mehr ab. Lagertafeln sind kürzer
und damit größer. Meckern bei Warenstau: je Haus alle 25 bis 40 s, insgesamt höchstens alle 12 s. Kinder waren schon
vorher vor Matsch sicher.

## Prototyp 44

Warnungen: Sind weniger Portionen da als Errlinge, wird die Essenszahl rot und einmal „Das Essen wird knapp!“
gemeldet (erneut erst, wenn zwischendurch wieder Vorrat da war). Eine Baustelle, bei der 60 s lang kein Material
ankommt, wird einmal gemeldet (höchstens eine Meldung je Minute). Im Tutorial schweigt beides.

## Prototyp 43

Die Tafel eines fertigen Wohnhauses sagt, ob Nachwuchs unterwegs ist (in Prozent) oder was fehlt: freies Bett,
Laune (mindestens 50 im Schnitt) oder Essen (Errlinge plus 3).

## Prototyp 42

Kaningos suchen sich jetzt den Weg zu Feldern (vorher auf kleinen Karten oft an Landengen gescheitert: im Test 11,
jetzt 16 von 16 Karten mit Besuch). Über gegnerischen Häusern stehen keine Schilder mehr, auch keine
Schadensanzeige. Unter der Warenleiste zeigt ein Balken grob das Kräfteverhältnis, blau links gegen rot rechts
(Errling 1, fertiges Haus 2, Raufbold zusätzlich 3).

## Prototyp 41

Unter der Tagesuhr steht „Tag n“ (nicht im Tutorial, dort steht die Zeit). Hohe Tafeln, vor allem die des Rathauses,
werden so verschoben und notfalls verkleinert, dass sie bei nahem Zoom nicht mehr oben aus dem Bild ragen.

## Prototyp 40

Die Hasen-Kängurus heißen im Spiel „Kaningos“. Die Feldtafel zeigt „Bauern: n/2 (zu zweit doppelt so schnell)“ und
„Kaningos-Schreck: n/1“. Ein Raufbold arbeitet nie als Bauer: Auf ein Feld gesetzt wird er immer zum Schreck, auf
einem eigenen Platz neben den Bauern.

## Prototyp 39

Die Lupe zeigt bei Gebäuden jetzt Rezept, Eingang, Ausgang, Baumaterial, Aufwertungs- und Zaunkosten und das Ziel
des Lieferfadens. Schlafende Errlinge haben die Augen zu (vorher waren sie ins Kopfmodell eingebaut). Kinder
klingen beim Hochheben und Fallenlassen höher.

## Prototyp 38

Menüeinträge, für die der Trigger gehalten werden muss, tragen links das Halte-Symbol (Wand mit Trigger und
Ladebalken, Entwurf „F neu“); die Hinweissätze dazu sind entfallen.

## Prototyp 37

Hasen-Kängurus: Ab Minute 4 streifen sie tagsüber umher, höchstens 4 + Kartenbreite/12. An einem Feld ohne Zaun und
Wache bleiben sie 60–130 s sitzen und fressen: ein Hase kostet ein Drittel der Ernte, zwei kosten zwei Drittel, ab
drei gibt es nichts mehr und der Bauer jagt sie mit sinkender Laune. Ein Raufbold, auf das Feld gesetzt, wacht dort
(nach 90 s ohne Hasen sinkt seine Laune). Ein Zaun kostet 6 Bretter (wie Rathaus: sofort aus dem Lager) und hält
dauerhaft dicht. Keine Hasen im Tutorial; dort sind sie noch nicht erklärt. Stellschrauben in `Balance.cs`.

## Prototyp 36

Behoben: Eine Baustelle bekam kein Holz, wenn eine Werkstatt näher am Lager lag; die hat laufend Bedarf. Boten
beliefern jetzt Baustellen zuerst, und ein Lieferfaden zu einem Ziel mit Bedarf geht allem anderen vor.

## Prototyp 35

Magerer Boden: Ein Feld, das überwiegend auf braunem Hügelboden liegt, bringt nur den halben Ertrag (48 statt 24 s
je Ernte). Das Hügelland ist deutlicher braun gefärbt, der Bauplan wird dort gelb mit Hinweis, und der Computer
legt Felder auf grünen Boden, solange welcher in Reichweite ist. Auf 20 Karten sind 16 % des Landes Hügel.
Offen zur Diskussion: ob der Computer eine Fischerhütte bauen soll.

## Prototyp 34

Korn-Überhang und Lagergrenze: Das Lagerhaus nimmt je Ware höchstens 40, ein Feld braucht je Ernte 24 statt 18 s.
Der Computergegner baut Lagerhaus und Holzstapel, richtet die Zahl der Felder nach den Backstuben und zieht
Sammler ab, die ihre Last nirgends loswerden.

## Prototyp 33

Behoben: In Übungsdörfern lief nach längerer Zeit das Lager voll; dann holte niemand mehr Waren ab und die
Sammler blieben stehen. Im Tutorial bleiben jetzt höchstens 40 je Ware liegen (`PracticeStoreSystem`).
In echten Partien gilt die Lagergrenze unverändert.

Außerdem, auch in echten Partien: Ein Bote mit Last, für die nirgends Platz war, blieb für immer stehen und
belieferte keine Baustelle mehr. Er legt sie jetzt im Rathaus oder Lager obendrauf; Holzfäller und Steinklopfer
bringen ihre Last bei vollem Lager direkt dorthin, wo sie gebraucht wird.

## Prototyp 32

Partien beginnen knapp: 4 Stämme, 2 Steine, 8 Brote, keine Bretter (vorher 16 / 12 / 24 / 4); das Tutorial bleibt
gefüllt (`MatchSettings.Stocked`). Behoben: Nach einem Neustart des Tutorials konnte die alte Tafel stehen bleiben;
beim Zuschauen zeigen Sonnenuhr und Vorratsleiste die gesehene Welt.

Damit der Computergegner mit dem knappen Start zurechtkommt, beschafft er erst fehlendes Material und schickt
Bauarbeiter nur noch an belieferbare Baustellen (vorher stand die Wirtschaft ab Minute 5 still). Partien Computer
gegen Computer dauern jetzt 30–51 min.

## Prototyp 31

Tutorial zu zweit: Spieler 2 übt am anderen Rathaus, in Rot (`MatchSettings.OtherSide`) und bei Abendlicht; die erste
Tafel sagt, dass jeder auf seiner eigenen Karte spielt. Doppelte „Du siehst …“-Hinweise behoben (beide schauten
gleichzeitig).

## Prototyp 30

Erstes Refactoring nach SOLID, ohne gewollte Verhaltensänderung: `PlayerController` in Werkzeug- und Anzeigeklassen
zerlegt, `GameApp` in Menüs, Meldungen und Tutorial-Leitung, Weltregeln als `ISimSystem`, `IPlayHost` geteilt.
Abgesichert durch `tests/Verhalten.cs` (Fingerabdruck ganzer Partien), neue Unittests für Texte und Hinsehen und den
unveränderten Selbsttest. Schnelle Übersetzungsprüfung: `sh tools/pruefen.sh`.

## Prototyp 29

„Überspringen“ erledigt die Aufgabe selbst (Gebäude, Arbeit, Waren, Werkzeugwahl), damit spätere Aufgaben
nichts vermissen (`Tutorial.Ueberspringen.cs`).

## Prototyp 28

Fehler behoben: Zu zweit konnte das Tutorial in **einem** Dorf landen, wenn beim Start der Wand des zweiten noch
nicht erfasst war. Jetzt genügt die Brille, und wer später dazukommt, bekommt nachträglich sein eigenes Dorf.

## Prototyp 27

„Untätige finden“ direkt nach „Holz“; Lesepause 3,5 s; Tutorial nennt mehrere Boten, Bauleute und Reparierende.

## Prototyp 26

Stick-Verschieben und Ziehen zählen im Tutorial getrennt; Tafel zum orangenen Rahmen; Einmal-Spiel-Menü mit
fester Größe.

## Prototyp 25

Wirkungslose Lieferfäden grau, Faden-Übung in Teil 2, grüner Haken mit „Weiter“ statt „Prima!“-Tafel.

## Prototyp 24

Modus Spieler gegen Spieler; Tutorial zu zweit in getrennten Dörfern, X-Blick als erste Tafel (die Tafel zum
Absprechen ist entfallen). **Nicht in zwei Brillen geprüft.**

## Prototyp 23

Rückmeldungen nachgerüstet (Tabelle in spielregeln.md). **Noch nicht gehört oder in Brillen gesehen:** die neuen
Geräusche, Größe und Lage der Pfeile.

## Prototyp 22

Zwei Patt-Lücken im Computergegner geschlossen: Verstärkung zur Fahne, Jagd auf Errlinge ohne Haus (im
Endstadium auch mit kleinem Trupp). Geprüft mit 216 Partien KI gegen KI, halbe davon ohne Fels: alle
entschieden, die längste nach 115 Minuten.

## Prototyp 21

Kriegswirtschaft (siehe spielregeln.md): Ausbildung, Sold, Proviant, Turmmunition und Reparatur kosten Waren,
Kinder verbrauchen Essen, im Rathaus höchstens 40 je Ware. Computergegner: Er teilte ab etwa Minute 20 keine
Arbeit mehr zu (jeder Eingriff ging ins Stupsen Hungriger, ein unerfüllbarer Wunsch blockierte alle weiteren);
behoben. Tutorial Teil 3 mit Tafel „Krieg kostet“. **Noch nicht von Menschen gespielt:** Zahlen sind Startwerte.
Volle Lager führen öfter zu Gewitterwolken, und nach 180 s laufen die Arbeiter davon.

## Prototyp 20

Tutorial Teil 1: Zu zweit wird X jetzt vor der ersten gemeinsamen Aufgabe geübt, danach erklärt eine Tafel die
beiden Spielersymbole (absprechen, der andere schaut mit X zu). Neuer Schritt „Untätige finden“ (Y), der selbst
für Untätige sorgt.

## Prototyp 19

„Unser Volk“ etwa doppelt so groß (zwei Spalten). Tutorial: Spielersymbole bei gemeinsamen Aufgaben, 5 s
Lesepause mit ablaufendem Rahmen, „Weiter draufhalten“ als Balken über der Karte (und nur noch für den, der es
noch vor sich hat). Zeiger des Mitspielers sichtbar, X zeigt seine Sicht. Menü nur noch auf der Systemtaste,
Untätige suchen jetzt auf Y. **An den Brillen noch zu prüfen:** kommt die Systemtaste im Spiel an?

## Prototyp 18

Verstärkung per Fahne (im Tutorial Teil 3 erklärt), eigene Raufmarke grün, Eck-Symbole weiter außen.

## Prototyp 17

Nachtangriffe des schweren Gegners; Geweckte bleiben 40 s wach (vorher legten sie sich nachts sofort wieder hin).

## Prototyp 16

Raufmarken, bemannte Türme, Klopfen/Gerangel/Gähnen, 1 s Halten, Tutorialtafel über der Statusleiste,
Tutorial bis zum Feierabend durchgehend hell.

## Prototyp 15

Angler mit Rute, Schnur und Schwimmer, Blick zum Wasser; größere Sonne in der Tagesuhr.

## Prototyp 14

Tag und Nacht mit Tagesuhr; nachts wird gemeinsam geschlafen. Tutorial erklärt „Unser Volk“ (Taste B).

## Prototyp 13

Halten mit Ladebalken, rotes X, Boten-Anzeige, Tutorial-Teil 4 (Launen und Feierabend).

## Prototyp 12

Zu zweit macht jeder die Bedienschritte selbst. Stimmen aus einer Sprechstimme statt aus dem Synthesizer
(Variante B, höher gestimmt).

## Prototyp 11

Wunsch: Stimmen und mehr Leben. Umgesetzt: „oooo“ beim Hochheben, „aaaa“ beim Loslassen, Meckern bei Warenstau,
wiegende Bäume, springende Fische.

## Prototyp 10

Rathaus fasst 150; Menüs und Infotafeln bleiben beim Drehen der Karte dem Betrachter zugewandt.

## Prototyp 9

Rückmeldung: Lagergrenzen anzeigen; Stick-Symbol höher und weiter rechts. Umgesetzt wie beschrieben.

## Prototyp 8

Rückmeldung zu 6: Tutorial prima; Bestandsschilder ragten ins Haus; Stick-Modus als festes Symbol; Ende zu
grob; Lupenübung erledigte sich zufällig. Umgesetzt: Schilder über Dachhöhe, Modussymbol in der Brettecke,
Lupe 5 s, Tutorial in drei Teilen mit vorbereiteten Dörfern.

## Prototyp 7

Rückmeldung: ausgeschriebene Warennamen sind sperrig. Umgesetzt: gezeichnete Symbole in Bestandsanzeige,
Baumenü, Bauschildern, Stapeln und Gewitterwolken-Meldung; Zeichenerklärung in der Übersicht (B).

## Prototyp 6

Rückmeldung: Tutorial klappt; Bauschild zu groß; Steuerung umstellen. Umgesetzt: Stick verschiebt, Stick-Druck
schaltet auf Drehen/Zoomen (Anzeige oben rechts), 1/2 blättern Werkzeuge, Ortsschilder kleiner und
durchscheinend. **Zu prüfen an der Wand:** ob der Stick-Druck als `WandButton.Three` ankommt.

## Prototyp 5

Rückmeldung: Kacheln wirkten wie Minecraft, Figuren und Häuser zu eckig. Umgesetzt: gemalter Boden mit
fließenden Konturen, rundere Modelle, Schindeldächer, Ähren, saubere Schildränder. Geprüft im stummen Selbsttest
und an Bildschirmbildern. Vier Augenbilder auf der GTX 1060: nah etwa 6 ms, Gesamtansicht 10 bis 14 ms
(Grenze bei 60 B/s: 16 ms). **An der Brille noch nicht geprüft.**

## Prototyp 4

Rückmeldung vom ersten Brillentest: Schrift zu klein, Schilder standen senkrecht, Beenden zu leicht getroffen,
Einstieg überfordernd. Umgesetzt: größere Schrift auf hellem Grund, zur Brille geneigte Schilder, Meldungen am
Brettrand, neues Startmenü mit Nachfrage, Tutorial. Geprüft im stummen Selbsttest (Menüs und alle
Tutorial-Schritte). **An der Brille noch nicht geprüft:** Neigung, Schriftgröße, Lage am Rand.

## Prototyp 3

Aus den Erfahrungen der Nachbarsitzungen (Marbles, Forest): Blickpunkt in der Flächenmitte des XE-Bretts,
Zeiger bleibt bei verlorener Wandverfolgung stehen, Brillenton tauschbar. Alles drei nur ohne Brillen gebaut,
nicht an echter Hardware erprobt.

## Prototyp 2

Neu seit Prototyp 1:
- Ratgeber: kurze Hinweise passend zur Lage
- Sägeblatt und Rauch bewegen sich, Essen und Ausbildung bekommen Symbole, Baumaterial liegt sichtbar am Bauplatz
- Zweiter Spieler im Selbsttest geprüft (beide greifen zugleich, ein gehaltener Errling ist vergeben)
- Schlafenszeiten gestaffelt, Schläfer verteilen sich auf Häuser und Plätzchen

Geprüft: 7 Simulationstests, Selbsttest ohne Brillen (60 B/s; vier Augenbilder höchstens 6 ms auf GTX 1060).
**Nicht geprüft:** alles mit echten Brillen und Wands (Bild, Zielen, Maßstab, Bildrate, Ton je Brille), Hörprobe.

KI-Vergleich (je 6 Karten, 60 min Grenze): „Schwer“ gegen „Leicht“ 3 Siege, 2 Niederlagen, 1 offen;
„Mittel“ gegen „Leicht“ 4 Siege, 1 Niederlage, 1 offen. Die Stufen unterscheiden sich also noch zu wenig.

## Prototyp 1

Erster spielbarer Stand von Start bis Sieg/Niederlage.

## Als Nächstes

- Rückmeldungen vom Brillentest einarbeiten (Zeigerlage, Tafelgröße, Lesbarkeit, Bildrate)
- Stärke der Schwierigkeitsgrade schärfen
- Animationen verfeinern (Kitzeln, Tratsch, Feierabend), mehr Geräusche

## Offene Fragen an den Auftraggeber

1. **Kampf:** Vorläufig raufen abgesetzte Errlinge in Gegnernähe; die Raufschule macht stärkere „Raufbolde“,
   besiegte Errlinge laufen davon. Passt das, oder soll es anders/harmloser/strategischer sein?
2. **Transport:** Vorläufig „Bote“ (Errling auf ein Lager setzen) plus Lieferfaden. Fühlt sich das richtig an?
