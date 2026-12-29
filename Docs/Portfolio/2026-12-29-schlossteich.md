# Der Schlossteich

**Wie ich das Ufer als Wasserstelle gestaltet habe**

*Petrusilius’ Schloss · Level Design und Environment Art · Blender und Unity 6 URP · Oktober bis Dezember 2026*

![Der Blick über die flache Steinplatte auf helles Wasser, Rohrkolben und Seerosen vor der Schlossmauer](media/2026-12-29-schlossteich/titel.jpg)

*28. Oktober · Blick vom Ende des Steinwegs. Zwischen den gelben Gräsern bleibt eine Stelle offen, an der man direkt ans Wasser treten kann.*

Petrusilius braucht Wasser für den Garten und die Küche. Dafür wollte ich einen kleinen Teich innerhalb der Schlossmauern anlegen. Wer am Turm vorbeikommt, soll das Wasser entdecken, den Zugang finden und mit dem Kübel bis ans Ufer gelangen. Als später auch der Zombie mit einer Pfanne zum Teich lief, zeigte sich, wie genau dieser letzte halbe Schritt stimmen muss.

[Zum Ufertest mit dem Zombie](#wo-kann-der-zombie-wasser-holen) · [Spieltest vom 28. Dezember ansehen](media/2026-12-28-kuechenroutine/2026-12-28-kuechenroutine.mp4#t=240)

## Wie viel Landschaft passt neben den Turm?

![Der runde Turm links im Vordergrund, daneben der Teich in der Ecke des ummauerten Gartens](media/2026-12-29-schlossteich/turm.jpg)

*4. November · Vom Turm aus sieht man die Lage im Garten. Die Aussenmauer fasst den Teich an zwei Seiten ein.*

Mich interessierte die reduzierte Naturdarstellung in *Alba: A Wildlife Adventure*. Für meinen Schlosshof wollte ich mit wenigen deutlich unterschiedlichen Formen auskommen. Schon im begrenzten Raum zwischen Turm und Mauer sollten sich beim Gehen mehrere Ansichten ergeben. Aus der Entfernung erkennt man die Wasserfläche. Am Rand treten die Pflanzen in den Vordergrund. Beim Blick nach unten sieht man den Boden und die untergetauchten Blätter.

## Oktober · Wasser und Pflanzen

![Frühe Unity-Ansicht mit vereinzelten Rohrkolben, Seerosen und noch weitgehend freiem Ufer](media/2026-12-29-schlossteich/erste-flaeche.jpg)

*21. Oktober · Früher Aufbau in Unity. Die ersten Pflanzengruppen stehen bereits, die Wiese reicht fast überall unmittelbar bis ans Wasser.*

Ich formte eine Mulde im Terrain und legte eine separate Wasserfläche darüber. Dort, wo die Böschung die Fläche schneidet, entsteht die sichtbare Uferlinie. So konnte ich die Form des Beckens verändern und den Wasserspiegel unabhängig davon einstellen.

Für die **Rohrkolben** modellierte ich die Halme in Blender und übertrug ihren Farbverlauf mit Cycles in eine Textur. Beim ersten Backversuch war die Verbindung der Materialknoten fehlerhaft. Für den erneuten Versuch führte ich den Farbverlauf in die Grundfarbe des Materials und wählte die separate Bildtextur als Backziel aus.

Die **Seerosen** stellten eine andere Anforderung. Wenn sich das Wasser hebt und senkt, fällt ein starres Blatt sofort auf. Zwei überlagerte Wellen bestimmen die Höhe der Wasseroberfläche. Die Schwimmkomponente nutzt dieselbe Berechnung für Höhe und Neigung der Blätter. Für bewegliche Gegenstände kamen Wasserwiderstand und optionaler Auftrieb hinzu. Ein systematischer Vergleich verschiedener Gegenstände ist noch offen.

## 25. Oktober · Vom Einzelstein zur Uferlinie

![Fünf unterschiedlich grosse, facettierte Ufersteine aus der Blender-Studie](media/2026-10-25-ufersteine/01-steinfamilie.png)

*Blender · Fünf Grundformen vom Kiesel bis zum grossen Akzentstein. Beim Vergleich mit glatter Schattierung gefielen mir die sichtbaren Flächen von Shade Flat besser.*

![Die verschiedenen Steinformen zum Grössenvergleich nebeneinander in Unity](media/2026-12-29-schlossteich/steine.jpg)

*Unity · Direkt neben den Rohrkolben konnte ich abschätzen, wie gross die Steine im Spiel wirken.*

| Erste Bepflanzung | Steine in Gruppen |
| --- | --- |
| ![Die Uferlinie vor dem Platzieren der Steine](media/2026-12-29-schlossteich/ufer-vorher.jpg) | ![Eine Steingruppe links und ein einzelner grösserer Fels im hinteren Wasserbereich](media/2026-12-29-schlossteich/ufer-nachher.jpg) |

Die Grössenunterschiede wurden erst beim Platzieren interessant. Links bilden mehrere kleine Steine einen Übergang vom Schilf ins Wasser. Der grössere Stein steht weiter hinten für sich. Die Seerosen rechts behalten Platz und die vordere Uferkante bleibt zugänglich. Die [Blender-Studie zu den Ufersteinen](2026-10-25-ufersteine.md) zeigt die einzelnen Silhouetten in weiteren Ansichten.

## 27. Oktober · Wie klar soll das Wasser sein?

Ich wollte einen freundlichen, klaren Teich. Die Mitte durfte dunkler werden, solange man vom Ufer aus noch erkennen konnte, was unter der Oberfläche liegt. Dafür musste ich zuerst entscheiden, wie viel Detail der Grund verträgt.

| Erster Bodenversuch | Zweiter Bodenversuch |
| --- | --- |
| ![Dicht gekörnte braune Erdstruktur unter den Wasserpflanzen](media/2026-12-29-schlossteich/boden-grob.jpg) | ![Ruhigere, flächigere Erde mit einzelnen Rissen unter denselben Pflanzengruppen](media/2026-12-29-schlossteich/boden-ruhig.jpg) |

*Die Steine und Pflanzengruppen dienen als Vergleich. Links zieht die feine Körnung meinen Blick auf den Boden. Rechts kann ich die Blätter leichter voneinander unterscheiden.*

| Helle Dreiecke an der Oberfläche | Stärkere Färbung in der Tiefe |
| --- | --- |
| ![Deutlich sichtbare helle Facetten am flachen Ufer](media/2026-12-29-schlossteich/facetten.jpg) | ![Farbtest mit dunkler Teichmitte und hellem Saum in der Draufsicht](media/2026-12-29-schlossteich/tiefe.jpg) |

Bei bewegtem Wasser fielen einzelne helle Dreiecke stark auf. Ich reduzierte die Wellenbewegung und die Helligkeitsunterschiede zwischen den Facetten. Dann nutzte ich die Tiefeninformation der Kamera, um das flache Ufer transparenter zu halten. Die Draufsicht half mir, die Verteilung der Farbe zu beurteilen. Ob das Wasser freundlich wirkt, entschied ich aus Spielerhöhe.

Im gespeicherten Material *Teichwasser* geht helles Türkis (#75C7B6) in dunkles Blaugrün (#397C83) über. Die Deckkraft steigt dabei von 20 auf 60 Prozent. So lässt sich die Böschung unter Wasser weiterverfolgen.

## 28. und 29. Oktober · Den Zugang sichtbar machen

![Ein unregelmässiger Weg aus Trittsteinen führt zwischen hohen Gräsern zur flachen Platte am Teich](media/2026-12-29-schlossteich/zugang.jpg)

*28. Oktober · Annäherung aus dem Garten. Die Trittsteine enden in einer Lücke zwischen zwei hohen Grasgruppen.*

Beim Bepflanzen entstand ein Zielkonflikt. Ein dichter Saum macht die Wasserlinie abwechslungsreicher, verdeckt aber aus Spielerhöhe den flachen Stein. Ich bündelte die hohen Halme seitlich des Zugangs. Die Trittsteine führen auf die freie Stelle zu. Der grössere, flache Stein am Ende bietet Platz zum Stehen.

| Direkt am Rand | Unter der Oberfläche |
| --- | --- |
| ![Kurze und hohe Grasbüschel zwischen Stein und Wasser](media/2026-12-29-schlossteich/graeser.jpg) | ![Untergetauchte Pflanzen am abfallenden Grund und die Kante des Standsteins](media/2026-12-29-schlossteich/unterwasser.jpg) |

Für die Vegetation kombinierte ich die eigenen Rohrkolben mit stilisierten Pflanzen aus einem Asset-Paket. Die kleinen Gruppen am Grund machen die Tiefe auch dann erkennbar, wenn man die gegenüberliegende Böschung nicht sieht.

Beim **Fisch** konnte ich auf eine vorhandene Schwimmanimation und zwei Bewegungsskripte zurückgreifen. Sechs Wegpunkte geben den Bewegungsraum vor. Der Fisch wechselt sein Tempo und dreht allmählich zum nächsten Ziel. Ein Editor-Test simuliert zwei Minuten und misst dabei den Abstand zu Grund und Oberfläche. Ein gespeichertes Testergebnis liegt für diese Fallstudie nicht vor.

## Wo kann der Zombie Wasser holen?

| 17. November · Standfläche | 27. Dezember · Schöpfversuch |
| --- | --- |
| ![Der Zombie beugt sich auf der Steinplatte am Teich nach vorne](media/2026-12-29-schlossteich/standplatz.jpg) | ![Der Zombie steht mit der Pfanne vor dem Körper am Rand des Teichs](media/2026-12-28-kuechenroutine/teich.jpg) |

Der Zombie erreichte den Stein und hielt die Pfanne vor sich. Trotzdem meldete die Routine beim Dezember-Test, dass der Uferpunkt inzwischen nicht mehr als offenes Wasser verfügbar war. Das Bild allein hätte mich leicht zu der Annahme verleitet, er stehe bereits richtig.

Die Ursache für die schwierige Zielsuche liegt in der Form des Teichs. Die rechteckige Wasserzone reicht unter die Böschung. Auch ein Fels kann innerhalb der Zone liegen. Ein Punkt im Rechteck sagt deshalb wenig darüber aus, ob sich eine Pfanne dort eintauchen lässt.

Ich trennte die Suche in drei Fragen.

1. **Wo liegt Wasser frei?** Das System tastet das Ufer in einem Raster von 25 cm ab. Es prüft die Wasserfläche und die Höhe des festen Bodens einschliesslich der Felsen. Bewegliche Gegenstände und Figuren zählen dabei nicht als Grund.
2. **Wo können die Füsse stehen?** Vom Wasserpunkt aus sucht der Zombie landwärts einen trockenen Standplatz mit einem vollständigen Weg über das NavMesh.
3. **Wohin reicht die Pfanne?** Nach der Ankunft prüft er die Stelle erneut. Die Routine sucht innerhalb von 70 cm nach mindestens 15 cm Wassertiefe. Scheitert der Versuch, kann der Zombie einen anderen Standplatz ansteuern.

Beim Test trat noch ein zweiter Fehler auf. Die Meldung *Teichziel mit HP3_WaterBody fehlt* verwies auf die Objektzuordnung. Zwei Objekte hiessen *Pond*. Entscheidend war das übergeordnete Objekt mit der Wasserzone. Bei diesem Fehler hätte eine Verschiebung des Steins nichts bewirkt.

Im späteren Kochdurchlauf gelang das Wasserholen. Die [technische Notiz zur Ufermessung](../PondShore.md) beschreibt die Prüfpunkte in Unity. Die [Fallstudie zur Küchenroutine](2026-11-21-zombie-kochablauf-interaktionen.md) verfolgt den Weg bis zur fertigen Suppe.

## Dezember · Der Teich im Klangbild des Gartens

Die Grillen sollten nur in Teichnähe hörbar sein. Ich band das Zirpen räumlich an den Teich und stimmte es auf das Wetter ab. Bei Regen wird es leiser, bei Gewitter verstummt es. Nach dem Regen kehren die Grillen verzögert zurück. Im Turm werden Lautstärke und hohe Frequenzen gedämpft. Wie gut sich der Teich zwischen Vogelstimmen und vorbeifliegenden Bienen nach Gehör finden lässt, bleibt eine Frage für den nächsten Hörtest.

## Was ich aus den Spieltests mitnehme

Die flache Steinplatte hat für mich drei Aufgaben bekommen. Sie gliedert die Uferlinie, bildet das sichtbare Ende des Wegs und gibt der Figur einen Standplatz zum Schöpfen. Am deutlichsten wurde der Unterschied zwischen **einen Ort finden** und **eine Handlung verstehen** beim eigenen Spieltest. Ich wusste, wie ich den Kübel füllen konnte. Trotzdem war mir bei der Pfanne nicht klar, ob der Gang zum Teich der naheliegende Weg war.

Im nächsten Test würde ich einer Person ohne Einführung die Aufgabe geben, Wasser für die Suppe zu holen. Ich würde beobachten, wohin sie zuerst geht, wo sie stehen bleibt und woran sie erkennt, dass die Pfanne voll ist. Das zeigt mir, ob ich den Weg, die Standfläche oder die Rückmeldung am Gefäss verbessern muss.

---

**Material und Nachweise** · Eigene Projektaufnahmen aus Blender und Unity, für die Bildvergleiche teilweise zugeschnitten. Die Bildfolge zeigt verschiedene Arbeitsstände. Für den Fisch und die Tonmischung sind die Projektdateien die Grundlage. Die Fotos belegen weder die Schwimmbewegung noch die räumliche Wirkung des Tons.

<details>
<summary>Entwicklungsstände im lokalen Git-Verlauf</summary>

| Datum | Stand |
| --- | --- |
| 12.10.2026 | 0c6f256 · Teich und Wasserfläche |
| 22.10.2026 | cea612a · Seerosen, Wasserhöhe und Physik |
| 25.10.2026 | d7596d0 · Ufersteine |
| 28.10.2026 | 7399302 · Texturen und Wasser-Shader |
| 29.10.2026 | de32321 · Teichgrund, Pflanzen und Fisch |
| 20.11.2026 | ba4cba8 · Uferabfrage und Navigation |
| 24.–26.12.2026 | 1a7058f und 842c7b3 · Umgebungsgeräusche und Wetter |

</details>
