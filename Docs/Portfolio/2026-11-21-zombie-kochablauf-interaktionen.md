# Vier Tomaten für Petrusilius

**Wie ein Zombie den Weg vom Garten zum Herd findet**

HP.3 · Level Design und interaktive Spielwelt · Unity 6 · 20. November bis 29. Dezember 2026

![Der Zombie trägt den gefüllten Korb die steinerne Wendeltreppe hinauf](media/2026-12-28-kuechenroutine/treppe.jpg)

*Die Küche liegt über dem Garten. Auf der schmalen Wendeltreppe muss der Zombie den Korb durch die Kurve tragen, ohne die Ernte zu verlieren. Standbild bei 02:00.*

**[Vollständigen Spieltest vom 28. Dezember ansehen · 7:36 Minuten · MP4](media/2026-12-28-kuechenroutine/2026-12-28-kuechenroutine.mp4)**

Für Petrusilius habe ich einen Gehilfen entwickelt, dem er die Arbeit in der Küche überlassen kann. Der Zombie erntet vier Tomaten, trägt sie in den Turm, holt Wasser am Teich und kocht Suppe. Für das Level Design war eine Frage entscheidend. **Wie viel Platz braucht eine Figur, um mit vollen Händen in diesem Schloss zu arbeiten?**

Ein Durchgang kann für den Zombie breit genug sein und trotzdem die Tomaten aus dem Korb streifen. Ein Zielpunkt auf dem Herd bringt ihn dicht an die Pfanne, lässt ihn aber auf die Kochplatte steigen. Um solche Stellen zu finden, habe ich denselben Ablauf zuerst als Petrusilius gespielt und dann den Zombie beobachtet.

> **Stand vom 29. Dezember** · Im Video ist noch zu sehen, wie die Tomaten auf dem Küchenboden liegen. In späteren Spieltests funktionierten die Türen auf der Kochroute und der Zombie nahm die Tomaten direkt aus dem Korb. Beim Gehen durchquert er teilweise noch Korb oder Pfanne. Das Abnehmen vom Herd und das Servieren sind offen.

## Der Weg durch das Schloss

### Garten und Tor

| Erster Versuch am Zaun | Begehbare Fläche in Unity |
| --- | --- |
| ![Am Zaun liegen drei Tomaten ausserhalb des Korbs](media/2026-12-28-kuechenroutine/zaun.jpg) | ![Die blau markierte Navigationsfläche verläuft beidseits des Gartenzauns](media/2026-12-28-kuechenroutine/navmesh.jpg) |

*27. Dezember · Links die verlorene Ernte am Turm, rechts die Kontrolle der Wege im Unity-Editor.*

Am Anschluss des Zauns an die Turmmauer fand der Zombie eine Abkürzung. Einem Zaunstück fehlte der Box Collider. Beim Durchqueren verlor er Tomaten und konnte den Auftrag nicht mehr beenden. Ich prüfte die Zaunsegmente und den vorgesehenen Durchgang getrennt. Die festen Segmente begrenzen den Weg, während der Zombie das Gartentor selbst öffnen kann.

![Der Zombie greift bei den Pflanzen eine reife Tomate](media/2026-12-28-kuechenroutine/ernte.jpg)

*00:40 · Die Ernte beginnt bei den Pflanzen. Bei 01:20 ist der Korb mit Tomaten zu sehen.*

### Die Haupttür auf drei Wegen

Die erste Lieferung gelang. Erst als ich die Tür hinter dem Zombie wieder schloss, zeigte sich der Fehler. Auf dem Weg zum Teich lief er durch die geschlossene Tür. Auf dem Rückweg öffnete er sie schon vom Teich aus. Die Routine löste das Öffnen unmittelbar nach dem Wasserholen aus.

Ich löste die Türaktion vom Kochauftrag. Jetzt prüft der Zombie in der Nähe des Durchgangs seinen Weg und das Türblatt. Er wartet, bis die Tür offen ist. Weil das aufgeschwenkte Blatt selbst im Weg stehen kann, spart die Navigation dessen Fläche im geöffneten Zustand aus. Im anschliessenden Spieltest funktionierte die Haupttür auf der Kochroute. Die Kellerklappe erhielt dieselbe Hindernisfunktion, wurde in diesem Durchlauf aber nicht geprüft.

### Am Teich

![Der Zombie steht mit der Pfanne auf einem flachen Stein am Teich](media/2026-12-28-kuechenroutine/teich.jpg)

*27. Dezember · Der Stein bietet einen Standplatz. Beim Versuch, Wasser zu schöpfen, meldete die Routine, dass der gewählte Uferpunkt nicht mehr als offenes Wasser verfügbar war.*

Am Ufer brauchte ich zwei getrennte Ziele. Die Füsse des Zombies müssen sicheren Boden erreichen, die Pfanne muss über ausreichend tiefes Wasser gelangen. Für wiederholte Tests konnte ich mit vier Tomaten im Korb direkt in der Küche oder beim Teich beginnen. Den normalen Start behielt ich als Gegenprobe bei. In einem Test fand der Zombie beim Einstieg in der Küche keinen Weg zur Pfanne, während er sie nach der regulären Lieferung aufnahm.

### Vom Korb zur Suppe

| 06:00 · Zutaten | 07:32 · Ergebnis |
| --- | --- |
| ![Lose Tomaten am Küchenboden neben dem Weg zur Pfanne](media/2026-12-28-kuechenroutine/boden.jpg) | ![Rote, dampfende Tomatensuppe auf dem Herd neben dem Zombie](media/2026-12-28-kuechenroutine/suppe.jpg) |

Im November hatte ich viel Zeit darauf verwendet, dass der Zombie rollende Tomaten wieder aufheben konnte. Beim Anschauen des ganzen Durchlaufs fiel mir auf, wie seltsam der Ablauf wirkte. Warum trägt er die Ernte vorsichtig die Treppe hoch, um sie anschliessend auf den Boden zu kippen?

Ich liess den Korb an seinem Platz. Der Zombie beugt sich vor, greift eine Tomate, hebt sie über den Rand und trägt sie zur Pfanne. Die Bodenaufnahme bleibt für herausgefallene Früchte erhalten. **Die direkte Entnahme hat im anschliessenden Spieltest funktioniert.** Eine Aufnahme dieses überarbeiteten Griffs steht noch aus.

## Was der nächste Spieltest zeigen soll

- **Bewegungsraum** · Den Korb einmal an der Wand und einmal frei im Raum abstellen. Bei allen vier Wegen zur Pfanne beobachten, ob Beine oder Körper die Gefässe durchdringen.
- **Rückmeldung** · Beim Absetzen der Pfanne fehlt ein Geräusch. Aus Spielersicht soll zudem erkennbar sein, wann die Suppe fertig ist.
- **Abschluss des Auftrags** · Der Zombie bleibt bei der dampfenden Suppe stehen. Pfanne vom Herd nehmen, schöpfen und servieren sind noch offen.

Für einen nächsten Videovergleich würde ich die Kamera seitlich auf Korb, Zombie und Pfanne richten. So sind der Griff über den Rand und der freie Weg zwischen den Gefässen gleichzeitig sichtbar.

---

## Entwicklungsprotokoll vom November 2026

- **Projekt:** HP.3 – *Petrusilius’ Schloss*
- **Bereich:** Level Design, Environment & World Building, NPC-Gameplay, Unity-Physik und Navigation
- **Werkzeuge:** Unity 6 (C#, NavMeshAgent / AI Navigation, Animator, Rigidbody, Collider), Visual Studio, Console, Git und Chat-basierte Fehlersuche
- **Status:** **Zusammenhängender Kochdurchlauf im Gameplay-Video vom 23.11.2026 dokumentiert; Robustheit und weitere Tests offen**
- **Zeit:** Keine vollständig verlässliche Start-/Endzeit dokumentiert; die hier ausgewerteten Screenshots und Tests stammen vom **20.–21.11.2026**.
- **Integrationsstand:** In der lokalen Unity-Szene wurden Teilabläufe erfolgreich getestet, gleichzeitig gab es Regressionen bei der Pfannenaufnahme und Herdnavigation. Dieser Portfolio-Eintrag synchronisiert **keine Gameplay-Scripts oder Szenendaten** nach GitHub.
- **Bezug:** [Zombie und Wendeltreppe (15.11.)](2026-11-15-zombie-wendeltreppe-navmesh.md) · [Vom Garten zur Tomatensuppe (04.11.)](2026-11-04-garten-zur-tomatensuppe.md)

## Session_S – Ausgangslage und Ziel

Im Schloss wird der Zombie zum tollpatschigen Gehilfen Petrusilius’. Vorhanden war eine Interaktionskette aus vier Tomaten ernten, in einem beweglichen Korb transportieren, durch die Schlosstür und die enge Wendeltreppe zur Küche gehen sowie Korb abstellen. Der Transport über die Treppe war bereits in einer vorherigen Session debuggt und als funktionierend bestätigt worden.

**Session-Ziel:** Den Ablauf zu einer nachvollziehbaren Kochhandlung ausbauen. Der Zombie soll den Korb ausleeren, die Tomaten vom Boden aufnehmen, in die Pfanne legen, gegebenenfalls Wasser am Teich holen, das Herdfeuer entzünden und die Pfanne auf der Kochfläche absetzen. Eine vorbereitete Pfanne (genügend Wasser und vier Tomaten) soll einen direkten Einstieg bei der Feuerinteraktion ermöglichen.

**Erfolgskriterium:** Der NPC kann die Stationen autonom und plausibel verbinden, ohne Gegenstände physikalisch wegzustossen, auf den Herd zu laufen oder beim ersten unerreichbaren Griffpunkt endgültig abzubrechen.

## Arbeitsschritte und Iterationen

### 1. Tomaten aus dem Korb – Physik und Zustandsprüfung

Nach dem Ausschütten rollten die Tomaten teils lange über den Küchenboden. Die Küchenroutine wartete zunächst nur begrenzt auf eine stabile Position und konnte bei Zeitüberschreitung abbrechen. Ein Abbremsen mittels Rigidbody-Dämpfung und das Erkennen einer kurzen Ruhephase wurden eingeführt. Die Arbeit zeigte: **Physikalisches Stillliegen** und **erfolgreich greifbare Position** sind zwei getrennte Zustände.

In einem Test blieben mehrere Tomaten unerreicht; die Console meldete beispielsweise:
```text
[Zombie Kuechentomaten] Nur 2/4 Tomaten in der Pfanne.
Ripe_Tomato_4: Bodenobjekt nicht greifbar – Handabstand nicht gemessen;
Standpositionen getestet: 0, NavMesh 0, Etage 0, Pfade 0
```
Dies bedeutet **nicht**, dass die Hand zwingend zu kurz ist. Die Suche fand für diese Tomate nicht einmal einen zulässigen Kandidaten. Daraufhin wurden die Standortsuche und später zeitlich wiederkehrende Prüfungen erprobt, damit der Spieler eine fehlende Tomate versetzen kann, ohne den gesamten Auftrag neu zu starten. Der vollständige Vier-Tomaten-Durchlauf wurde in dieser Session **nicht durchgehend zuverlässig bestätigt**.

### 2. Isolierter Einzelfall: eine Tomate aufnehmen

Um die Kopplung von Navigation, Bücken, Handbewegung und Objektphysik getrennt prüfen zu können, entstand ein **separater Test `ZombieTomatoPickup.cs`**. Dieser wird in der Szene per **F** in Reichweite von Petrusilius gestartet, während der normale `ZombieBehaviour`-Component für den Einzeltest deaktiviert ist.

Die ersten Versionen zogen die Tomate scheinbar magnetisch zur Hand oder verweigerten den Griff wegen kleiner Abstände (beispielsweise **0,27 m Handabstand** gegenüber **0,22 m Toleranz**). Anschliessend wurde die Armbewegung mit der Tomatenbewegung verbunden. Ein weiteres Problem: Ein starker Wurf konnte den beweglichen Korb wegschleudern. Die kontrollierte Lösung führte die Tomate **über die Korböffnung** und liess sie **ohne Wurfimpuls** hineinfallen.

**Belegter Zwischenstand:** Der Nutzer bestätigte für den Einzeltest ausdrücklich: **„Perfekt“**. Die erprobte Greif- und sanfte Ablagelogik wurde anschliessend in die grössere Küchenroutine zurückübertragen. Das Wiederverwenden der Einzeltestlogik bei *mehreren* Tomaten erforderte zusätzliche Iterationen.

### 3. Bedingte Aufträge: vorbereitete Pfanne erkennen

Für eine bereits vorbereitete Pfanne sollte der Zombie keine unnötigen Wege ausführen. Dafür wurden die Daten des vorhandenen `RainCollector` (`FillLevel`) und die Fruchterkennung der `BucketContents`-Logik herangezogen. Der frühe Startcheck wurde verbessert, weil `BucketContents.ContainsBody()` bestimmte Rigidbody-Zustände, etwa kinematische Früchte, nicht mitzählt.

Eine Console-Meldung bestätigte die Unterscheidung von Wasserstand und Zutatenzahl, z. B. **„Wasser 100 %, Tomaten in Pfanne 0/4: normaler Auftrag“**. Andere Tests gelangten über den vorbereiteten Zustand direkt zur Herdinteraktion. **Entscheidend ist die tatsächliche Inhaltsprüfung, nicht allein der sichtbare Wasserstand.**

### 4. Herd anzünden – Zielpunkte und Navigation

Das bestehende `StoveFireInteractable.Interact()` kann bereits Flammen, Licht, Klang und das Verkohlen des Brennholzes steuern. Für den Zombie wurden getrennte Zielpunkte eingeführt:

- **`Zombie_StoveStandPoint`:** Standpunkt des Zombies **auf dem Küchenboden vor dem Herd**.
- **`StovePotPlacePoint`:** Position, an der der **Topfboden auf der Herdplatte** aufliegen soll.

Zunächst waren die Zielpunkte im Inspector vertauscht. Dadurch konnte der Zombie auf der Herdoberseite landen. Auch spätere automatische NavMesh-Suchen hielten Abstände ein, prüften aber teilweise nicht zuverlässig, **ob die Position innerhalb des Herdkorpus lag**. In einem Test war das Feuer an und die Pfanne korrekt oben, aber **der Zombie stand selbst auf dem Herd** – ein funktionaler Teilerfolg mit sichtbar ungültigem NPC-Verhalten.

Mit zusätzlichen Sicherheitsbedingungen sollte die Herdoberfläche von erlaubten NPC-Standplätzen ausgeschlossen werden. Allerdings entstand dadurch eine Regression: Der Zombie stand sichtbar vor dem Feuer, die Console meldete rund **1,01 m Abstand bei 2,20 m Reichweite**, dennoch wurde die Feuerinteraktion blockiert. Die Sicherheitsbedingungen mussten danach für *Feuer bedienen* und *Pfanne abstellen* getrennt betrachtet werden.

**Level-Design-Lektion:** Ein Objektziel und eine begehbare Standfläche sind nicht dasselbe. Kollisionsgeometrie, NavMesh und Greifdistanz müssen aufeinander abgestimmt sein. Die Herdoberfläche muss in der gebackenen Navigation ausgeschlossen beziehungsweise als **Not Walkable** markiert werden, ohne den Küchenboden davor zu sperren.

### 5. Kochtopf aufnehmen und auf der Herdplatte absetzen

Das Aufnehmen der Pfanne hatte beim früheren **Wasserholen am Teich** bereits funktioniert. Nach Erweiterung um den Herdbesuch war der Ausgangspunkt anders: Der Zombie stand zunächst am Feuer und suchte **von dort aus** einen Griffstandplatz bei der Pfanne.

Laufzeitdiagnosen der Pfannenaufnahme zeigten:
```text
[Zombie Pot Diagnose]
Kandidaten: 384 | NavMesh: 0 | Stockwerk: 0
Freier Abstand: 0 | Vollstaendige Pfade: 0
```
An anderer Stelle war die Pfanne erreichbar, aber der Abstand der beiden Hände zu den Griffen betrug rund **0,30–0,33 m**. Es wurden mehrere alternative Standplätze und vorsichtig tolerantere Greifversuche erprobt. Die spätere flexible Ablage prüft die Zielposition des Topfs, bevor er losgelassen wird. **Die robuste Gesamtfunktion blieb dabei offen**: In einem Playtest stand der Topf auf der Herdplatte, aber die NPC-Standposition war falsch.

## Entscheidungen und technische Erkenntnisse

| Thema | Erkenntnis / Entscheidung |
|---|---|
| **Einzeltest statt Vollauftrag** | Greifen und sanftes Ablegen zunächst isoliert mit `ZombieTomatoPickup.cs` nachweisen. |
| **Navigation vor Greifdistanz** | Bei `NavMesh: 0` helfen zusätzliche Arm-Toleranzen allein nicht. Ursache in NavMesh-Sampling, Etagenbezug oder unpassender Standfläche suchen. |
| **Physik beim Ablegen** | Gegenstände über die Öffnung führen und mit möglichst geringem Impuls freigeben statt in den Behälter zu schleudern. |
| **Begehbarkeit vs. Interaktionsziel** | `Zombie_StoveStandPoint` und `StovePotPlacePoint` trennen; Herdplatten sind keine NPC-Standplätze. |
| **Sicherheit und Regressionen** | Strengere Einschränkungen verhindern einen Fehler, können aber vorher funktionierende Interaktionen blockieren. |
| **Datengetriebener Auftrag** | Früh prüfen, welche Schritte durch bereits vorhandenes Wasser und Tomaten übersprungen werden dürfen. |
| **Wiederholung / Spielerhilfe** | Unerreichbare Tomaten später erneut prüfen; dadurch entsteht ein flexiblerer Weltzustand statt eines einmaligen Skriptdurchlaufs. |

## Architektur-Rückblick: mehr als 2'000 Zeilen Küchenroutine

Die fortlaufende Integration brachte die `ZombieKitchenRoutine.cs` laut Entwicklungsstand auf **über 2'000 Zeilen**. Damit wuchs das Risiko, mit einer Korrektur an der Pfanne versehentlich Feuer, Korb oder Navigation zu beeinflussen.

**Nächster Architektur-Schritt, noch nicht umgesetzt:** Den Code zunächst **verhaltensneutral** in mehrere `partial class ZombieBehaviour`-Dateien aufteilen: Auftragskoordination, Navigation / Standplatzsuche, Tomatengreifen, Pfannentransport und Herdinteraktion. Später sollen daraus wiederverwendbare NPC-Fähigkeiten mit gemeinsamen Fehler- und Wiederholungsmechanismen entstehen. Neue Aufträge könnten dann Fähigkeiten kombinieren, statt neue monolithische Routinen zu duplizieren.

## Screenshots und Medienbelege

| 20. November · Ausgeschüttete Tomaten | 21. November · Suche nach einem Standplatz |
| --- | --- |
| ![Tomaten verteilen sich am Küchenboden](media/2026-11-21-zombie-kochablauf/01-tomaten-am-boden.jpg) | ![Unity-Console bei der Diagnose der Pfannenaufnahme](media/2026-11-21-zombie-kochablauf/02-standplatz-diagnose.jpg) |

| Auf dem Herd | Vor dem Herd |
| --- | --- |
| ![Zombie steht neben der Pfanne auf dem brennenden Herd](media/2026-11-21-zombie-kochablauf/03-pfanne-feuer-erfolg-und-problem.jpg) | ![Zombie steht auf dem Küchenboden vor dem Herd](media/2026-11-21-zombie-kochablauf/04-kuechen-standpunkt.jpg) |

*21. November · Links erreicht die Pfanne die Herdplatte, aber auch der Zombie steht darauf. Rechts stimmt sein Standplatz. Die strengere Prüfung der Reichweite verhinderte in diesem Versuch jedoch den nächsten Handgriff.*

**Bereits im Repository verfügbarer Kontext (keine Aufnahme dieser Zombie-Session):** [Gameplay-Video „Vom Garten zur Tomatensuppe“](media/2026-11-04-garten-zur-tomatensuppe-kurz.mp4?raw=true). Dieses zeigt die räumliche Spielumgebung und die bestehende Spieler-Kochhandlung. Die [Dokumentation der Turmmauer](2026-11-01-turmmauer.md) enthält zudem Originalaufnahmen des Schlossturms.

## Nachtrag vom 23.11.2026 – Gameplay-Video als Ergebnisnachweis

Der Entwickler hat am 23.11.2026 eine zusammenhängende Gameplay-Aufnahme bereitgestellt: **`Zombie_Citchen_Routin(1).mp4`**, Länge **6:10,7 Minuten**, Original **2030 × 1342 Pixel / 30 fps** mit Ton. Die Aufnahme dokumentiert einen fortgeschrittenen Stand der autonomen Zombie-Kochroutine **nach** den oben beschriebenen Debugging-Iterationen.

### Beobachtbare Stationen (ungefähre Timecodes)

| Videozeit | Sichtbares Verhalten / Portfolio-Relevanz |
|---|---|
| **0:00–1:15** | Zombie im Garten, Aufnahme von Tomaten und Arbeit am Korb; Ausgangspunkt und Interaktionsobjekte werden sichtbar. |
| **1:15–2:15** | Transport Richtung Turm und Weg über die Wendeltreppe zur Küche; räumliche Verbindung zwischen Garten und Kochstelle. |
| **2:15–3:15** | Zombie trägt die Pfanne nach draussen, gelangt zum Teich und schöpft Wasser. |
| **3:15–4:45** | Rückweg mit der Pfanne, Küchenarbeit und Umgang mit ausgeschütteten Tomaten. |
| **4:45–5:15** | Brennendes Herdfeuer und Pfanne auf der Herdplatte. Der Zombie steht bei diesem Durchlauf **neben** dem Herd, nicht auf ihm. |
| **5:15–6:10** | Kochphase mit sichtbarer Flüssigkeitsbewegung, Dampf und abschliessendem Farbwechsel zur roten Tomatensuppe. |

**Neuer belegbarer Stand:** Im Video ist ein **zusammenhängender Kochdurchlauf bis zum sichtbaren Suppenergebnis** aufgezeichnet. Das ist ein wichtiger Fortschritt gegenüber den vorherigen Einzeltests und Regressionen. Die exakte Anzahl der einzeln eingelegten Tomaten lässt sich aus dieser Übersicht nicht für jeden Frame unabhängig bestätigen. Ein gelungener Durchlauf belegt ausserdem **noch keine** hundertprozentige Robustheit bei anderen Gegenstandspositionen oder NavMesh-Situationen.

**Medienstatus:** Das Video wurde für die Portfolio-Ablage zusätzlich als rund **18 MB grosse MP4-Fassung (960 Pixel Breite, 15 fps)** vorbereitet; sechs aussagekräftige Standbilder wurden extrahiert. Die Binärdateien sind zum Dokumentationszeitpunkt **noch nicht im GitHub-Medienverzeichnis**. Es werden deshalb hier bewusst keine nicht existierenden Medienlinks gesetzt. Vorgesehene Ablage: `Docs/Portfolio/media/2026-11-23-zombie-kochdurchlauf/`.

**Auswahl der sechs Videostandbilder:** `01-tomate-pfluecken.jpg`, `02-wendeltreppe.jpg`, `03-wasser-holen.jpg`, `04-kueche-tomaten.jpg`, `05-pfanne-herd.jpg`, `06-fertige-tomatensuppe.jpg`.

### Aktualisierung der Reflexion

Die Aufnahme bestätigt, dass die Aufgabenfolge **Garten → Treppe → Teich → Küche → Herd → Suppe** im aktuellen Prototyp nicht nur als Plan existiert, sondern in einem aufgezeichneten Run zusammenspielt. Für eine Portfolio-Präsentation zeigt gerade die Kombination aus räumlicher Führung und selbstständigem Umgang mit physischen Gegenständen den Designwert. Die dokumentierten Fehlversuche bleiben dennoch relevant: Sie zeigen, welche Grenzen der Standplatzsuche und NPC-Architektur für spätere Aufgaben noch bestehen.


## Session_E – Ergebnis und Reflexion

### Erreicht / beobachtet
- **23.11.2026:** Durchgehende Videoaufzeichnung von Gartenarbeit und Transport über Wasserholen und Herd bis zum sichtbaren Ergebnis einer roten Suppe. Für diesen Lauf steht der Zombie beim Kochen neben dem Herd.
- Funktionierenden **Einzeltest** zum Aufnehmen einer Tomate und sanften Ablegen in einen Korb entwickelt; Nutzer bestätigte den Erfolg.
- Funktionierende Teile der Zombie-Kochroutine erweitert: Korb ausleeren, einzelne Bodentomaten aufnehmen und in die Pfanne ablegen.
- Zustandsorientierten Startcheck für Wasser und Tomaten eingeführt; direkte Herdinteraktion bei vorbereitetem Gericht erprobt.
- Funktionierenden Feuer-Effekt und eine **einzelne** Topfablage auf der Herdplatte im Play Mode sichtbar beobachtet, jedoch mit fehlerhafter NPC-Position.
- Wiederholungsansätze für unerreichbare Tomaten und alternative Standplätze entwickelt.

### Offen / nicht zuverlässig nachgewiesen
- Alle vier ausgeschütteten Tomaten in **jedem** Durchlauf aufnehmen.
- Sicherstellen, dass der Zombie nach dem Anzünden stets **auf dem Küchenboden** bleibt.
- Den im Videodurchlauf beobachteten erfolgreichen Ablauf Feuer → Topf aufnehmen → Topf abstellen **wiederholt** und unter unterschiedlichen Startpositionen auf NavMesh-/Greifregressionen testen.
- Die aktuelle lokale Szenen- und Scriptversion kontrolliert nach GitHub synchronisieren.
- Medienbilder in die geplante GitHub-Ablage einspielen, sobald ein Binärdatei-Upload möglich ist.

### Reflexion

Die Iterationen verdeutlichen, dass **begehbarer Weg**, **physikalische Erreichbarkeit** und **tatsächlich ausgeführte Interaktion** separat gemessen werden müssen. Die häufigen lokalen Korrekturen haben das Verhalten in Teilen robuster gemacht, aber bei jeder neuen Aufgabe neue Abhängigkeiten erzeugt. Für das Portfolio ist gerade diese Grenze zwischen Level-Geometrie, Gameplay-Verhalten und Systemarchitektur wertvoll. Der nächste sinnvolle Schritt ist deshalb weniger eine weitere Sonderregel als eine **stabile, modular testbare Grundlage** für Navigation und Greifen.

## Portfolio-Ergebnis

### Kurztext

Der am 23.11.2026 aufgezeichnete vollständige Kochdurchlauf ergänzt die folgenden technischen Lernschritte um einen sichtbaren, zusammenhängenden Ergebnisnachweis: vom Garten bis zur rot werdenden Suppe auf dem Herd. Die Stabilität über mehrere unterschiedliche Testläufe ist weiterhin zu evaluieren.

In *Petrusilius’ Schloss* soll ein Zombie als tollpatschiger Gehilfe selbstständig Zutaten einsammeln, Gefässe transportieren und am Herd kochen. Ich verband Navigation über einen engen Schlossturm, physikalisches Greifen und zustandsabhängige Aufträge zu einer zunehmend komplexen Interaktionsschlaufe. Isolierte Playtests halfen, das Greifen und sanfte Ablegen von Tomaten zuverlässig zu entwickeln; Console-Diagnosen deckten anschliessend Grenzfälle zwischen NavMesh, Standplatz und Herdgeometrie auf. Die Arbeit zeigt meinen Schwerpunkt an der Schnittstelle von **Level Design, Environmental Interaction und Technical Gameplay** – einschliesslich der Entscheidung, eine zu gross gewordene Routine in wiederverwendbare Module zu überführen.

### Nächste Schritte aus Sicht des November-Tests

- [ ] Herdfläche im **NavMesh** zuverlässig als nicht begehbar markieren; sicherer Boden-Standplatz bleibt erreichbar.
- [ ] Feuer und Topfablage mit getrennten, nachvollziehbaren Reichweitenprüfungen testen.
- [ ] Gezielte Nahaufnahme der vier einzeln aufgenommenen Tomaten und Wiederholung mit veränderten Ausgangspositionen dokumentieren.
- [ ] Aktuelle Gameplay-Scripts kontrolliert versionieren und den stabilen Stand im Repository sichern.
- [ ] `ZombieKitchenRoutine.cs` in kleinere, **verhaltensneutrale** Module aufteilen.
- [ ] Das November-Video und sechs Videostandbilder in den Repository-Medienordner hochladen.
