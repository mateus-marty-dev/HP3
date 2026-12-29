# Ein Garten zum Selberbauen

**Wie Hammer, Schaufel und Säge den Schlosshof verändern**

*Petrusilius’ Schloss · Level Design, Environment Art und Interaktionsdesign · Blender und Unity 6 · September bis Dezember 2026*

![Blick über den niedrigen Holzzaun auf drei Erdreihen und den Werkzeugschuppen an der Schlossmauer](media/2026-12-29-gartensandbox/garten.jpg)

*5. Dezember · An der Mauer stehen Schuppen und Pflanzreihen. Die offene Wiese davor lässt Platz für eigene Wege, Beete und kleine Zäune.*

Wo würde ich einen Weg anlegen, wenn ich jeden Tag mit einem vollen Kübel vom Teich zu meinen Tomaten müsste? Diese Frage hat meinen Entwurf für den Garten verändert. Zuerst hatte ich selbst festgelegt, wo das Gemüse wächst. Später wollte ich als Petrusilius entscheiden können, wie ich den Platz zwischen Schuppen, Turm und Gartenzaun nutze.

**Spielbarer Stand am 29. Dezember** · Mit drei Werkzeugen lassen sich Wege, Beete und kleine Zäune anlegen und wieder entfernen. Auf den vorbereiteten Beeten wächst Gemüse, das sich ernten lässt. Auf einem selbst angelegten Beet fehlt noch der Schritt von der Saat zur Pflanze.

[Zur Platzierung mit Werkzeugen](#drei-werkzeuge-eine-bedienung) · [Zur offenen Aussaat](#was-auf-dem-neuen-beet-noch-fehlt) · [Spielaufnahme vom 4. November](media/2026-11-04-garten-zur-tomatensuppe-kurz.mp4)

## September · Was lässt sich ernten?

| Die einzelne Frucht | Der erste Anbauplatz |
| --- | --- |
| ![Rote und grüne Tomaten an einer Pflanze im frühen Unity-Prototyp](media/2026-12-29-gartensandbox/tomate.jpg) | ![Drei Tomatenpflanzen unter einem einfachen Dach in der grauen Testszene](media/2026-12-29-gartensandbox/prototyp.jpg) |

*17. und 19. September · Zuerst prüfte ich die Pflanze aus der Nähe. Zwei Tage später standen mehrere Exemplare unter einem einfachen Dach.*

Die erste Frage beim Ernten war für jede Gemüsesorte eine andere. Bei der Tomate möchte ich eine Frucht abnehmen und die übrigen hängen lassen. Bei der Karotte greife ich nach dem Grün und ziehe die ganze Pflanze heraus. Eine Kartoffel soll sich einzeln von der Wurzel lösen.

Gerade bei der Kartoffel wirkte sich der Modellaufbau direkt auf die Handlung aus. An den importierten Knollen hing jeweils ein dünnes Stück Wurzel. Ich trennte die Geometrie, damit beim Aufnehmen nur die Knolle mitkommt. Bei den Tomaten lag der Ursprung einzelner Modelle am Pflanzenfuss. Für eine glaubwürdige Position in der Hand musste ich die sichtbare Frucht ausrichten.

### Wasser als gemeinsame Ressource

Das Beet speichert die Feuchtigkeit für die ihm zugeordneten Pflanzen. Trocknet die Erde aus, pausiert das Wachstum. Nach dem Giessen läuft es an derselben Stelle weiter. Der frühe Prototyp erlaubte, die Feuchtigkeit direkt per Taste zu erhöhen. Später kamen der Kübel und der Regen hinzu. So wirkt sich das Wetter auf die Arbeit im Garten aus.

Am 4. November konnte ich [den Weg vom Garten bis zur Tomatensuppe](2026-11-04-garten-zur-tomatensuppe.md) in einem Durchlauf aufnehmen. Das Video zeigt die Versorgung und Ernte auf den vorbereiteten Flächen. Der freie Gartenbau kam im Dezember dazu.

## Dezember · Was bleibt fest, was darf sich ändern?

| Aufteilung von oben | Blick vom Turm |
| --- | --- |
| ![Aufsicht auf Turm, Mauer, Beetstreifen und freie Rasenfläche](media/2026-12-29-gartensandbox/grundriss.jpg) | ![Ansicht vom Turm in Richtung Baum und Beetstreifen mit niedrigem Holzzaun](media/2026-12-29-gartensandbox/zaun.jpg) |

*2. Dezember · Die Aufsicht zeigt den verfügbaren Raum. Vom Turm aus lässt sich beurteilen, wie viel vom Garten hinter dem niedrigen Holzzaun sichtbar bleibt.*

Ich wollte die Gestaltung auf den vorhandenen Garten begrenzen. Mauer, Turm und äusserer Gartenzaun geben den Rahmen vor. Die beiden Gartentore verbinden die Fläche mit dem übrigen Hof. Innerhalb dieses Rahmens kann der Spieler kleinere Zäune setzen, Wege krümmen und die Grösse der Beete wählen.

Dabei entstand ein Problem am Rand. Eine Schaufel kann noch auf den Rasen innerhalb des Zauns zeigen, während ein grosses, gedrehtes Beet schon auf der anderen Seite endet.

![Massstäblicher Plan der Baufläche mit sieben Eckpunkten und zwei Beispielen für die Prüfung der Beetgrenzen](media/2026-12-29-gartensandbox/bauflaeche.svg)

*Links die Baufläche aus den sieben lokalen Grenzpunkten der Unity-Szene. Rechts zwei vergrösserte Beispiele für die Grenzprüfung. Sie zeigen mögliche Platzierungen.*

Für jede Vorschau prüft das System alle vier Ecken der gedrehten Grundfläche. Danach prüft es, ob eine ihrer Kanten die Gartengrenze schneidet. Das ist gerade am Knick im Plan wichtig. Dort könnten alle Ecken innerhalb liegen und eine lange Kante trotzdem ein Stück ausserhalb verlaufen.

## Drei Werkzeuge, eine Bedienung

Der gehaltene Gegenstand bestimmt, was am Boden erscheint. Der Spieler kann das Ergebnis aus derselben Perspektive beurteilen, aus der er später mit dem Kübel durch den Garten geht.

| Werkzeug | Aufgabe | Einstellbare Grösse | Dauer der Bewegung |
| --- | --- | --- | --- |
| Hammer | Wegstein setzen | 0,10 bis 1,00 m | 2 Sekunden |
| Schaufel | Beet anlegen | 0,50 bis 2,50 m | 3 Sekunden |
| Säge | Kleinen Zaun setzen | Feste Modulgrösse | 3 Sekunden |

*Werte der gespeicherten Unity-Szene. Die Grössen beziehen sich auf das jeweilige Platzierungsmass.*

### Hammer · Vom einzelnen Stein zum Weg

![Drei Wegsteinvarianten im Unity-Projektfenster](media/2026-12-29-gartensandbox/varianten.jpg)

*4. Dezember · Drei Varianten ausgehend von Pebble_Round_1. Die Unterschiede in der Silhouette bleiben auch bei ähnlicher Grösse sichtbar.*

| Ein Stein auf der Wiese | Eine Gruppe neben der Spielfigur |
| --- | --- |
| ![Ein einzelner heller Stein auf der freien Rasenfläche](media/2026-12-29-gartensandbox/stein.jpg) | ![Drei unterschiedlich grosse Wegsteine neben den Füssen der Spielfigur](media/2026-12-29-gartensandbox/weg.jpg) |

*5. Dezember · Beim ersten Stein prüfte ich den Bodenkontakt. In der Gruppe wurden die Abstände und der Massstab zur Figur besser sichtbar.*

Die ersten Versuche drehten sich um wenige Zentimeter. Zu viel Abstand liess die Steine wie einzeln verteilte Gegenstände wirken. Ich verringerte den Abstand und versetzte die Steine beim Platzieren um sechs Zentimeter nach unten. So liegen sie teilweise im Boden. Nach jedem gesetzten Stein wechselt die Vorschau automatisch zu einer anderen der drei Formen. Die Richtung des Wegs bleibt in der Hand des Spielers.

### Schaufel · Die Grösse vor dem Graben sehen

![Die Schaufel im Vordergrund und eine rötliche Beetvorschau neben einem bestehenden Erdhügel](media/2026-12-29-gartensandbox/beet.jpg)

*5. Dezember · Die rote Vorschau zeigt eine gesperrte Position. Aus dem Einzelbild lässt sich der genaue Ablehnungsgrund nicht bestimmen.*

Beim Beet ist die Vorschau besonders wichtig. Eine Reihe braucht deutlich mehr Platz als ein einzelner Stein. Die Schaufel prüft zusätzlich, ob der Boden flach genug ist und der Blick auf die Stelle frei bleibt. Eine gültige Position erscheint grün, eine blockierte rot.

Ein kurzer Rechtsklick entfernt ein selbst gesetztes Objekt. Halte ich die rechte Maustaste und drehe das Mausrad, ändere ich die Grösse. Damit beim Loslassen kein fertiges Beet verschwindet, merkt sich die Steuerung, ob ich während des Klicks die Grösse verändert habe.

### Säge · Eine zweite Ebene von Zäunen

Mit der Säge kann ich innerhalb des Gartens kleine Zaunabschnitte anordnen. Jedes Werkzeug entfernt nur seine eigenen platzierten Elemente. So kann ich eine Beeteinfassung verändern, ohne den äusseren Gartenzaun zu zerlegen. Das automatische Einrasten benachbarter Zaunstücke habe ich zurückgestellt. Am 7. Dezember waren die Schaufelbewegung sowie Grab- und Sägegeräusche abgestimmt.

<details>
<summary>Steuerung und Abbruch eines Bauvorgangs</summary>

- Mit Mausrad oder R drehe ich die Vorschau in 15-Grad-Schritten.
- Rechte Maustaste halten und scrollen verändert die Grösse von Steinen und Beeten.
- Ein Linksklick startet die Werkzeugbewegung. Der Baupunkt bleibt dabei fest.
- Wechsle ich das Werkzeug oder gehe zu weit weg, bricht die Aktion ab.
- Vor dem endgültigen Setzen werden Grenze und Hindernisse erneut geprüft.

</details>

## Was auf dem neuen Beet noch fehlt

| Saatgut für Karotten in Blender | Varianten im Schloss |
| --- | --- |
| ![Heller Saatgutsack mit Nähten, Kordel und Karottensymbol](media/2026-12-29-gartensandbox/saat.jpg) | ![Mehrere helle Sackformen im Innenraum der Unity-Szene](media/2026-12-29-gartensandbox/saecke.jpg) |

*23. Dezember · Das Karottensymbol ist ein Entwurf für die Erkennbarkeit der Sorte. In Unity habe ich die unterschiedlichen Sackformen nebeneinandergestellt.*

Das mit der Schaufel erzeugte Beet besitzt bereits einen Wasserspeicher. Die vorbereiteten Gemüsepflanzen kennen ihr jeweiliges Beet dagegen schon beim Spielstart. Diese Zuordnung fehlt auf der neu angelegten Fläche. Der Saatgutsack ist als Modell vorhanden. Man kann mit ihm noch keine Karotte säen.

Für den nächsten Durchlauf würde ich die Verbindung zuerst an einer einzigen Karotte prüfen. Ich lege ein Beet an, säe, giesse und beobachte, ob genau diese Pflanze auf die Feuchtigkeit dieses Beets reagiert. Erst wenn ich die Karotte anschliessend ernten kann, ist die ganze Handlung auf frei gewähltem Boden belegt.

## Spieltest Ende Dezember · Zwei Perspektiven auf denselben Garten

![Blick durch das geöffnete Gartentor zum Schuppen, der Zombie steht beim Tor](media/2026-12-29-gartensandbox/tor.jpg)

*27. Dezember · Am Tor treffen zwei Anforderungen aufeinander. Petrusilius muss den Durchgang erkennen, der Zombie muss ihn mit seiner Ladung benutzen können.*

**Als Petrusilius** wusste ich bereits, wo ich den Kübel füllen und wie ich giessen konnte. Mein eigener Durchlauf beantwortet deshalb noch nicht, ob jemand diese Handlung beim ersten Spielen entdeckt. Ausserdem reifte das Gemüse so schnell, dass ich kaum einen Grund hatte, den Wachstumszauber zu benutzen oder die Arbeit dem Zombie zu überlassen. Für die Demo möchte ich prüfen, wann sich das Zaubern im Garten tatsächlich lohnt.

**Beim Beobachten des Zombies** sah ich, wie er am festen Gartenzaun eine Abkürzung nahm und Tomaten verlor. Ein Zaunstück hatte keinen Box Collider. Nach der Korrektur der Wegfindung und der Türinteraktion funktionierte das Tor auf der Kochroute. Ob der Zombie auch einen neu gesetzten kleinen Zaun sicher umläuft, ist eine eigene offene Testfrage.

**Meine wichtigste Erkenntnis** war, dass sich ein Garten aus der Vogelperspektive gut aufteilen lässt, seine Qualität aber beim Arbeiten sichtbar wird. Ein Weg ist erst dann hilfreich, wenn ich mit dem Kübel ans Beet komme. Ein Zaun muss eine Grenze markieren und trotzdem einen brauchbaren Zugang lassen. Für den nächsten Vergleich möchte ich dieselbe Ernte einmal in einem offenen Garten und einmal zwischen selbst gesetzten Einfassungen beobachten.

---

[Der Schlossteich](2026-12-29-schlossteich.md) · [Vier Tomaten für Petrusilius](2026-11-21-zombie-kochablauf-interaktionen.md) · [Portfolioübersicht](README.md)

<details>
<summary>Quellen und Entwicklungsstände</summary>

Die zwölf Bilder sind teilweise zugeschnittene Originalaufnahmen aus dem Projekt. Der Flächenplan wurde für diese Fallstudie aus den Koordinaten von GardenBuildArea erstellt. Grundlage für die Auswertung sind die Spieltests, die [Notizen zum Gartenprototyp](../Concepts/GardenPrototype.md), die gespeicherte Szene und der lokale Git-Verlauf.

| Zeitraum | Beleg im Projekt |
| --- | --- |
| 6. bis 21. September | 42ae106, 8199407, 3bcf683 · Tomate, Wachstum und Wetter |
| 4. Oktober bis 1. November | 8db3400, 0c6f256, 7d7bab4 · Hammer, Werkbank und Schaufel |
| 2. Dezember | 6b15ccf, 35e7f74 · Zaunmodule, Tore und Einbau in die Szene |
| 6. Dezember | 8423382 · Gartenfläche, Platzierung und Werkzeuge |
| 9. bis 24. Dezember | fed48fe, ca8be5a · Saatgutsäcke und Wachstumszauber |

</details>
