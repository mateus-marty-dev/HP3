# HP3 – Portfolio

Diese Sammlung dokumentiert ausgewählte Entwicklungsschritte mit Gameplay-Material, Designentscheidungen und Erkenntnissen aus Playtests.

[Gemeinsamer Index: manuelle Sessions und wöchentliche Erfolgslogs](INDEX.md)

## Einträge

- **[29.12.2026 – Das Buch der kleinen Wunder](2026-11-21-buch-der-kleinen-wunder.md)** – Vom Blender-Modell über den beweglichen Buchrücken und die illustrierte Doppelseite bis zum Wachstumszauber in Unity.
- **[29.12.2026 – Ein Garten zum Selberbauen](2026-12-29-gartensandbox.md)** – Gartensandbox mit Werkzeugen, Baugrenzen und Pflanzenwachstum. Vom ersten Tomatenbeet zur frei gestaltbaren Gartenfläche.
- **[29.12.2026 – Der Schlossteich](2026-12-29-schlossteich.md)** – Vom ersten Wasser-Shader zur nutzbaren Wasserstelle. Bildvergleiche zu Ufergestaltung, Wassertiefe und Schöpfversuchen.
- **[29.12.2026 – Vier Tomaten für Petrusilius](2026-11-21-zombie-kochablauf-interaktionen.md)** – Vom Garten durch den Turm bis zum Herd. Die Fallstudie verbindet die November-Tests mit den Dezember-Iterationen, elf Bildern und einem vollständigen Spielvideo.

- **[15.11.2026 – Zombie-Navigation über die Wendeltreppe](2026-11-15-zombie-wendeltreppe-navmesh.md)** – NavMesh-Iteration, Küchen-Zielpunkt, Console-Diagnose (`remainingDistance = Infinity`) und erfolgreiche Korrektur der NPC-Interaktionsschlaufe; Bildbelege zum Hochladen vorbereitet.
- **[04.11.2026 – Vom Garten zur Tomatensuppe](2026-11-04-garten-zur-tomatensuppe.md)** – Spielbarer Ablauf von der Ernte bis zur fertigen Suppe, mit Video und Reflexion.
- **[01.11.2026 – Modulares Mauerwerk für den Schlossturm](2026-11-01-turmmauer.md)** – Blender-Zwischenstand mit zehn Originalaufnahmen.
- **[25.10.2026 – Modulare Low-Poly-Ufersteine](2026-10-25-ufersteine.md)** – Environment Art in Blender, inklusive drei Screenshots. Die Platzierung in Unity zeigt [Der Schlossteich](2026-12-29-schlossteich.md).
- **[Physikalischer Inhalt, direkte Steuerung](ContainerTransport.md)** – Behälter-Interaktion mit Tomaten, inklusive Gameplay-Video vom 25. Oktober 2026. Schwerpunkt: direkte Bedienung, beweglicher Inhalt und iterative Problemlösung.

## Neue Session anlegen

1. Vorhandene Einträge und das Development Log prüfen. Eine laufende Session weiterführen, statt denselben Inhalt doppelt anzulegen.
2. [TEMPLATE.md](TEMPLATE.md) nach `YYYY-MM-DD-kurzthema.md` kopieren. Bei mehreren Sessions zum gleichen Thema am selben Tag einen eindeutigen Zusatz verwenden.
3. **Session_S** zu Beginn für Ausgangslage, Ziel und Erfolgskriterium ausfüllen.
4. Während der Arbeit Versuche, Entscheidungen, verworfene Alternativen und Screenshot-Belege ergänzen.
5. **Session_E** am Ende für Ergebnis, Grenzen, Erkenntnisse und nächste Schritte ausfüllen. Bei laufenden Sessions bleibt es ein gekennzeichneter Zwischenstand.
6. Einen kurzen, belegbaren Portfolio-Text formulieren und die neue Session in dieser Portfolio-Übersicht verlinken.

## Screenshots ablegen

Bilder nach `Docs/Portfolio/media/YYYY-MM-DD-kurzthema/` hochladen. Der Unterordner entsteht mit dem ersten Bild; leere Platzhalterordner sind nicht nötig.

Dateinamen wie `01-ausgangslage.png`, `02-iteration.png` und `03-ergebnis.png` halten die Reihenfolge nachvollziehbar. Bildunterschriften beschreiben den sichtbaren Zustand, das Werkzeug und die relevante Änderung. Vergleiche möglichst aus gleicher Ansicht und mit gleicher Beleuchtung aufnehmen.

Bilder über relative Links in der Session einbinden, sobald sie tatsächlich vorhanden sind. Blender-Ergebnisse und spätere Unity-Nachweise getrennt kennzeichnen.

## Dokumentationsprinzipien

- Ziele, tatsächlich umgesetzte Schritte und noch offene Arbeiten unterscheiden.
- Keine Uhrzeiten, Messwerte, Tests oder Integrationsfortschritte erfinden.
- Ein zentrales Session-Dokument pro Arbeitseinheit pflegen; im Development Log genügt ein Link.
- Portfolio-Texte aus belegten Ergebnissen ableiten und nach späteren Tests gezielt aktualisieren.

[Development Log](../DevLog/DevLog.md) · [Zur Projektübersicht](../../README.md)
