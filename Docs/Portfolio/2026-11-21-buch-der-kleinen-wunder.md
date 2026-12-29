# Das Buch der kleinen Wunder

**Vom animierten Buchrücken zum ersten Wachstumszauber**

*Petrusilius’ Schloss · Prop Design, Animation und Interaktionsdesign · Blender und Unity 6 · November und Dezember 2026*

![Aufgeschlagenes Zauberbuch mit Keimling links und gerahmter Wachstumsformel rechts](media/2026-11-21-buch-der-kleinen-wunder/13-wachstum.jpg)

*Unity-Vorschau vom 28. November · Links erkennt man am Keimling, worum es geht. Rechts stehen die Worte, mit denen Petrusilius die Pflanze wachsen lässt.*

Ich wollte, dass ein Spieler im Studierzimmer etwas über Petrusilius erfährt, indem er dessen Buch benutzt. Dazu musste das Buch drei Dinge leisten. Auf dem Tisch sollte man es wiedererkennen, beim Blättern sollte sich das Papier glaubwürdig bewegen und auf der richtigen Seite sollte man entdecken, wie ein Zauber funktioniert.

Der entscheidende Schritt war die Aufteilung einer Doppelseite. In einer ersten Fassung musste ich das Blatt mit der Pflanze umdrehen, um die Formel zu sehen. Heute liegen Bild und Spruch nebeneinander. Die rechte Buchhälfte ist zugleich der Ort, an dem man mit dem Zauberstab die Formel auslöst.

**Stand vom 29. Dezember** · Für das Blättern und die Seitenbelegung liegen Unity-Prüfungen vor. Die Szene verbindet die rechte Seite mit dem Wachstumszauber. Ein durchgehender Spieltest vom Aufnehmen des Buchs bis zum sichtbaren Wachstum im Garten ist noch offen.

[Zur Seitenbelegung](#warum-die-formel-auf-seite-5-steht) · [Zum Wachstumszauber](#vom-tisch-zur-pflanze) · [Zur Gartensandbox](2026-12-29-gartensandbox.md)

## November · Gestaltung und Buchmechanik

- **Projekt:** HP.3 · Petrusilius’ Schloss
- **Bereich:** Prop Design, Animation, World Building und Interaktion
- **Werkzeuge:** Blender, Unity 6
- **Stand am 21. November:** Modell und Animation abgeschlossen · Pickup-Leseablauf im Play Mode noch offen
- **Zeit:** 21.11.2026, 19:40–21:40 Uhr (2 Stunden laut Zeitrapport). Die Rückschau umfasst auch frühere Arbeiten seit dem 5. November.
- **Integrationsstand:** Texturiertes Buch, FBX und Prefab in Unity. Tischinteraktion in ihrer früheren Fassung getestet. Physik und lageabhängiges Lesen in der späteren Fassung eingerichtet.

### Ausgangslage und Fokus

Petrusilius soll im Studierzimmer ein konkretes Objekt vorfinden, in dem Zauberformeln ihren Platz haben. Das Buch sollte im Raum als Zauberbuch erkennbar sein und sich glaubwürdig öffnen und seitenweise lesen lassen. Die Verbindung zum Wachstumszauber kam Ende November hinzu. Die [Konzeptnotizen](../Concepts/Magic.md) sammeln unter anderem Levitation, Feuer, Wachstum, Reparatur und Verwandlung als Ideen.

## Vom Einband zum beweglichen Seitenstapel

### 5. November – Gestaltung und erstes Blender-Modell

Die Coverstudien gingen von einer detailreicheren Vorlage zu einer flachen Low-Poly-Gestaltung mit matten Farbflächen über. Die Art Direction von *Alba: A Wildlife Adventure* war eine lose Referenz für vereinfachte Formen. Der dreizeilige Titel bekam die Mitte, Stern und Keimling rahmten ihn ein, Ranken blieben am Rand. Olivgrün, Ocker und der braune Rücken mit goldfarbenen Bändern gaben dem Buch eine wiedererkennbare Farb- und Formensprache. In der Coverphase wurde zuerst die Komposition beurteilt. Der Commit sichert das Blender-Modell sowie Farb-, Normal- und Höhenkarten aus der Texturarbeit. [Commit vom 5. November](https://github.com/mateus-marty-dev/HP3/commit/4ed4f7a)

![Olivgrüner Buchdeckel mit dreizeiligem Titel, Stern, Pflanzenmotiv und braunem Rücken in Blender](media/2026-11-21-buch-der-kleinen-wunder/08-einband.jpg)

*9. November · Der Keimling mit den sichtbaren Wurzeln taucht schon auf dem Einband auf. Auf der späteren Wachstumsseite wird dasselbe Motiv zur Erklärung des Zaubers.*

![Blender-Drahtgitter mit markierter Kante am Buchdeckel](media/2026-11-21-buch-der-kleinen-wunder/01-blender-deckelgeometrie.png)

*Blender, 5. November. Die markierte Aussenkante stammt aus der Frage zur gleichmässigen Abrundung.*

### 12.–15. November – Scharnier, Rücken und erste Seitenbewegung

Am 12. November kam eine separate Blender-Datei für die Seiten hinzu. Beim Öffnen des Frontdeckels entstanden sichtbare Abstände am U-förmigen Rücken und an den Zierbändern. Der Frontdeckel erhielt einen eigenen Drehpunkt, während der Rücken der Bewegung mit einer verformbaren Geometrie folgt. Im Wochenrückblick ist für den 14. November eine erste 180°-Umblätterbewegung festgehalten, bei der die Seitenform noch in Arbeit war. Der Commit vom 15. November enthält die weiterbearbeitete Seitendatei und Sicherungsstände aus der Arbeit am Hinterdeckel. [12. November](https://github.com/mateus-marty-dev/HP3/commit/0341310) · [15. November](https://github.com/mateus-marty-dev/HP3/commit/f33f4b7)

| Form der Seiten | Bindung beim Öffnen |
| --- | --- |
| ![Blender-Ansicht des gewölbten weissen Papiers am mittleren Falz](media/2026-11-21-buch-der-kleinen-wunder/09-einzelblatt.jpg) | ![Schrägansicht des aufgeklappten Deckels mit Rücken und goldenen Bändern](media/2026-11-21-buch-der-kleinen-wunder/10-ruecken.jpg) |

*14. und 21. November · In der frontalen Ansicht lässt sich die Wölbung vergleichen. Schräg von oben werden die Anschlüsse zwischen Rücken und Deckeln sichtbar.*

Für den ersten Bewegungstest löste ich ein Blatt aus dem mit Bézierkurve, Array und Spiegelung aufgebauten Stapel. Ich wandelte es in ein Mesh um und legte seinen Drehpunkt an den Falz. Zwischen Frame 1 und 30 drehte sich das Blatt um 180 Grad. Damit war die Richtung geklärt. Für die Form fehlte noch der Übergang von der Wölbung des rechten Stapels zur Wölbung des linken.

### 21. November – Zehn Seiten, realistischer Falz und Unity-Export

1. **Stapelreihenfolge.** Die zuerst umgeblätterte Seite wurde unten im Zielstapel abgelegt. Jede weitere Seite kommt darüber. Animierte Shape Keys formten den Falz in der jeweiligen Ablageposition.
2. **Öffnung und Seitenbewegung.** Die Animation beginnt geschlossen. Bis Frame 24 öffnet sich nur der Frontdeckel, während die Seiten auf dem Hinterdeckel liegen bleiben. Erst danach setzt das Blättern ein. Die Seitenwölbung wurde anhand der Seitenansichten überarbeitet und doppelte oder unbenutzte Blender-Actions wurden bereinigt.
3. **Import.** Der Export überträgt die Verformung von Rücken und Seiten in Blend Shapes. Das FBX enthält einen Öffnungsclip und zehn einzelne Seitenclips. Einzelne Clips erlauben es, die Buchbewegung pro Eingabe auszulösen und rückwärts abzuspielen. [Erster FBX-Stand](https://github.com/mateus-marty-dev/HP3/commit/b8b9cc5) · [Exportskript](../../BlenderSource/Study_Room/export_magic_book_unity.py)
4. **Bindekante.** Im Unity-Spielbild fiel auf, dass die beiden gewölbten Stapel in der Mitte auseinanderlagen. Beide Stapel wurden an derselben Mittellinie des Buchrückens ausgerichtet. Die Aussenkanten blieben beim Öffnen über dem jeweiligen Deckel. Die Korrektur wurde gespeichert, erneut exportiert und laut Entwicklungsprotokoll beim Vor- und Rückwärtsblättern in Unity geprüft. [Korrekturskript des gesicherten Arbeitsstands](../../Backups/MagicBook_Zentrierung_20261121_2048/center_binding.py)

![Blender-Prüfansicht des geschlossenen Buches](media/2026-11-21-buch-der-kleinen-wunder/02-blender-geschlossen.png)
![Blender-Prüfansicht mit offenem Buch und Seiten auf einem Deckel](media/2026-11-21-buch-der-kleinen-wunder/03-blender-deckel-offen.png)
![Blender-Prüfansicht nach dem Umblättern auf die andere Seite](media/2026-11-21-buch-der-kleinen-wunder/04-blender-umgeblaettert.png)

*Original-Prüfrender aus der Seitenform-Iteration. Frame 0 zeigt den geschlossenen Rücken, Frame 24 den geöffneten Deckel bei unverändertem Seitenstapel und Frame 54 den Stapel auf der Gegenseite. Die Bilder entstanden vor der späteren Zentrierung.*

![Unity-Spielansicht des offenen Buches mit Lücke zwischen den Seitenstapeln](media/2026-11-21-buch-der-kleinen-wunder/05-unity-seitenfalz-vor-korrektur.png)

*Unity, 20:45 Uhr. Der E/F-Hinweis ist sichtbar. Die Lücke zwischen den Stapeln war der Anlass für die Korrektur der Bindekante.*

### 21. November – Vom Tischbuch zum aufnehmbaren Gegenstand

Das Buch wurde als Prefab auf dem Tisch im Studierzimmer platziert. In der zunächst getesteten Fassung öffnete **E** das Buch und blätterte weiter, **F** blätterte zurück und schloss es am Anfang. Während einer Bewegung wurden weitere Eingaben gesperrt. Der Entwicklungs-Chat dokumentiert direkte E/F-Tests im Play Mode, separate Prüfungen aller zehn Seiten und den erneuten Blättertest nach der Bindekorrektur. Das [Editor-Prüfskript](../../Assets/Scripts/Editor/MagicBookSetup.cs) hält den damaligen Ablauf fest.

Mit der anschliessenden Pickup-Erweiterung änderte sich die Belegung. **E** nimmt das Buch auf oder legt es ab. **F / Linksklick** öffnet oder blättert weiter, **Q / Rechtsklick** blättert zurück oder schliesst am Anfang. Die Lesefreigabe prüft, ob das Buch abgelegt ist, sich langsam genug bewegt und mit dem Rückdeckel auf einer tragenden Fläche liegt. Der Transform **BackCoverOutside** liefert die Ausrichtung des Rückdeckels. [Interaktionsstand im Commit](https://github.com/mateus-marty-dev/HP3/commit/c3807a0) · [Eingaben](../../Assets/Scripts/Interaktion/PlayerInteraction.cs) · [Lesefreigabe](../../Assets/Scripts/Interaktion/ReadableBookInteractable.cs)

![Unity-Szenenansicht des geschlossenen Buchs auf dem Studierzimmertisch](media/2026-11-21-buch-der-kleinen-wunder/06-unity-buch-im-studierzimmer.png)

*Unity-Editor, 21:32 Uhr. Cover und Rücken sind in der Szene sichtbar. Der Inspector zeigt den Öffnungsclip und zehn Seitenclips. Die Felder für Pickup und Rückdeckel sind hier noch leer.*

![Unity-Inspector mit zugewiesenen Pickup- und Rückdeckelreferenzen](media/2026-11-21-buch-der-kleinen-wunder/07-unity-pickup-inspector.png)

*Unity-Editor, gegen 21:40 Uhr. Pickup und BackCoverOutside sind zugewiesen, die Schwerkraft ist aktiviert. Der Inspector dokumentiert die Einrichtung. Ob die Sensorachse richtig ausgerichtet ist und die Eingaben im Zusammenspiel funktionieren, bleibt zu prüfen.*

## Warum die Formel auf Seite 5 steht

![Titelblatt rechts neben der Innenseite des geöffneten grünen Buchdeckels](media/2026-11-21-buch-der-kleinen-wunder/11-titelblatt.jpg)

*25. November · Das Titelblatt übernimmt Stern, Ranken und Schriftanordnung vom Einband.*

![Gezeichnete Turmlandschaft im Vorwort links und Warnsymbol über den Regeln rechts](media/2026-11-21-buch-der-kleinen-wunder/12-vorwort.jpg)

*Seiten 2 und 3 · Die Turmzeichnung verweist auf den Ort, an dem man das Buch findet. Das grosse Warnsymbol hebt die Regeln vom Vorwort ab.*

| Gestaltungsentwurf vom 25. November | Unity-Vorschau vom 28. November |
| --- | --- |
| ![Entwurf der Doppelseite mit warmem Papier, Keimling und Spruch](media/2026-11-21-buch-der-kleinen-wunder/16-seitenentwurf.jpg) | ![Umsetzung derselben Komposition auf den gebogenen Seiten in Unity](media/2026-11-21-buch-der-kleinen-wunder/13-wachstum.jpg) |

Für den ersten Einbau lag das Wachstumsmotiv auf der Vorderseite von Blatt 2 und der Spruch auf dessen Rückseite. Beide Bilder waren korrekt ausgerichtet. Beim Umblättern verschwand aber die Illustration genau dann, wenn man die Formel lesen wollte. Ausserdem hatte das neue Motiv die Regeln auf Seite 3 verdrängt.

Ich stellte die Regeln wieder her und änderte die Materialzuordnung der Blattseiten. Jetzt teilen sich Erklärung und Handlung denselben Blick.

| Umgeblätterte Blätter | Links sichtbar | Rechts sichtbar |
| --- | --- | --- |
| 0 | Innendeckel | 1 · Titel |
| 1 | 2 · Vorwort | 3 · Regeln |
| 2 | 4 · Wachstum | 5 · Zauberspruch |

Die Korrektur liess sich getrennt von der Animation überprüfen. Der [Prüfbericht vom 28. November](../../Backups/MagicBook_Seiten45_20261128_140531/verification.txt) bestätigt die Zuordnung der vier Inhaltsseiten. Bei 33 geprüften Posen blieben die animierte Geometrie und alle elf Clips unverändert.

## Vom Tisch zur Pflanze

| Einrichtung der Blickbereiche | Aus der Spielkamera |
| --- | --- |
| ![Im Unity-Editor sind die räumlichen Prüfbereiche über dem geöffneten Buch sichtbar](media/2026-11-21-buch-der-kleinen-wunder/14-blickbereiche.jpg) | ![Offenes Buch mit Vorwort und Regeln auf dem Tisch neben dem Zauberstab](media/2026-11-21-buch-der-kleinen-wunder/15-leseansicht.jpg) |

*29. November · Links die Einrichtung am Tisch, rechts die Lesedistanz im Spiel. Die Spielaufnahme zeigt Vorwort und Regeln. Für das Auslösen des Wachstumszaubers muss man noch einmal umblättern.*

Beim Lesen und Zaubern hat derselbe Linksklick je nach Gegenstand in der Hand eine andere Aufgabe. Mit leeren Händen blättert Petrusilius. Mit dem Zauberstab in der Hand kann er eine Formel beginnen. In der gespeicherten Szene ist dieser Ablauf für **Wachstum** eingerichtet.

1. **Aufschlagen.** Das Buch liegt ruhig auf dem Rückdeckel. Nach zweimaligem Umblättern erscheinen Keimling und Formel gemeinsam.
2. **Formel finden.** Mit dem Stab in der Hand blickt Petrusilius aus höchstens drei Metern auf die rechte Seite. Die Hervorhebung zeigt die verfügbare Formel an. Die linke Illustration löst den Zauber nicht aus.
3. **Ziel wechseln.** Ein Klick startet die Sprachaufnahme und die Bewegung des Stabs. Während die Formel gesprochen wird, kann der Spieler den Blick vom Buch zur Pflanze führen.
4. **Wirkung prüfen.** Am Ende der Aufnahme prüft das Spiel das anvisierte Ziel in bis zu sechs Metern Entfernung. Eine geeignete Gemüsepflanze kann um eine Stufe wachsen. Lege ich den Stab vorher ab, bricht der Zauber ab.

Damit beeinflusst der Standort des Buchs die Benutzung. Vom Tisch im Studierzimmer aus liegt der Gemüsegarten ausser Reichweite. Im nächsten Test möchte ich das Buch deshalb mit in den Garten nehmen und so ablegen, dass ich die Formel lesen und mich während des Spruchs zum Beet drehen kann. Dabei interessiert mich besonders, ob die Zeichnung und das Leuchten ausreichen, damit jemand diesen Blickwechsel selbst entdeckt.

Auch die Wachstumsdauer spielt eine Rolle. Im Dezember reifte das Gemüse beim normalen Giessen so schnell, dass ich kaum einen Anlass hatte, das Buch überhaupt zu holen. Für die Demo möchte ich den Zeitaufwand beider Wege vergleichen und beobachten, wann Spieler von sich aus zum Stab greifen.

[Seitenerkennung](../../Assets/Scripts/Player/Magic/BookSpellGate.cs) · [Hervorhebung](../../Assets/Scripts/Player/Magic/BookSpellHighlight.cs) · [Ablauf am Zauberstab](../../Assets/Scripts/Player/Magic/MagicWandSpin.cs) · [Pflanzenwachstum](../../Assets/Scripts/Garden/PlantGrowth.cs)

## Ergebnis und Reflexion

### Erreicht

Das Buch hat eine eigenständige Gestaltung, einen animierten Rücken und zehn einzeln blätterbare Seiten. [Blender-Datei](../../BlenderSource/Study_Room/Magic_Book_Pages.blend), [Unity-FBX](../../Assets/GameObjects/Environment/Study_Room/Magic_Book_Pages.fbx) und [Prefab](../../Assets/GameObjects/Environment/Study_Room/Magic_Book_Interactive.prefab) sind im Repository vorhanden. Der frühere Tischablauf wurde im Play Mode geprüft. Für die spätere Pickup-Fassung sind Umsetzung und Inspector-Einrichtung belegt.

### Offen

- [ ] Im aktuellen Unity-Stand mit **E** aufnehmen, ablegen und die Lage auf dem Rückdeckel prüfen. Haltepunkt, Spieler-Collider und Sensorachse bei Bedarf kontrollieren.
- [ ] Nach dem Ablegen öffnen, vor- und zurückblättern und schliessen. Lesesperre bei falscher Lage, während Bewegung und in der Hand prüfen.
- [ ] Die Wachstumsseite vorwärts und rückwärts ansteuern. In beiden Fällen mit dem Stab die rechte Seite wählen und die Wirkung an derselben Pflanze vergleichen. Eine feste Regalposition bleibt eine Idee.

### Designentscheidungen und Erkenntnisse

- **Prop Design und World Building.** Der dekorative Titel und die wiederkehrenden Pflanzen- und Sternmotive geben dem Buch eine Identität. Die Platzierung auf dem Tisch verbindet es mit Petrusilius’ Arbeitsraum. Ob Titel und Symbole aus der Spielkamera lesbar sind, lässt sich mit einer Nahaufnahme und einer Aufnahme aus normaler Interaktionsdistanz beurteilen.
- **Animation.** Ein weicher Rücken, eine gemeinsame Bindekante und die Reihenfolge der Stapel verkaufen dieselbe Bewegung als gebundenes Papier. Die Seitenansicht machte den Falz überprüfbar. Das Spielbild zeigte danach das Auseinanderklaffen, das bei der isolierten Bewegung weniger auffiel.
- **Interaktionsdesign.** Getrennte Eingaben für Tragen und Lesen geben zwei Aktionen am selben Objekt einen festen Platz. Die Physikbedingung soll zum räumlichen Umgang mit dem Buch passen. Ob die Leseposition für Spielende zuverlässig erreichbar und verständlich ist, entscheidet der nächste Play-Mode-Test.

## Was ich aus dem Buchprojekt mitnehme

In Blender war die wichtigste Ansicht für mich das schmale Profil des Buchrückens. Dort konnte ich erkennen, ob das Papier beim Öffnen auf dem Deckel blieb. In Unity wurde der Blick von oben entscheidend. Erst aus dieser Perspektive fiel auf, dass die Stapel auseinanderlagen und später, dass Bild und Formel nicht gemeinsam zu sehen waren. Für künftige interaktive Requisiten würde ich die Sicht aus der Spielkamera schon beim ersten beweglichen Modell einplanen.

**Nächste Aufnahme** · Ein ungeschnittener Durchlauf soll zeigen, wie Petrusilius das Buch ablegt, bis zur Wachstumsseite blättert, den Stab zieht und die Pflanze anvisiert. Im Bild sollten die Rückmeldung am Buch und die Veränderung am Beet klar erkennbar sein.

**Quellen der Rückschau** · Die späteren Schritte sind in den Git-Ständen 83f7497 (Seitenbilder), c41f415 (Wachstumszauber) und ca8be5a (weitere Pflanzen) dokumentiert. Die Entwicklungsnotizen stammen aus «Zaubersystem entwickeln», «Zauberbuch-Ansichten ausschneiden», «Blender-Buchdeckel reparieren», «HP.3 Wochenstatus» und «Zeitübersicht klären». Die Bildbelege stammen aus Originalanhängen, dem lokalen Screenshot-Ordner und den Prüfrendern im Repository.
