# SusRate testen (Windows-PC mit Among Us)

## Vorbereitung (einmalig, ca. 5 Minuten)

1. **ZIP holen:** `SusRate-v0.1.0-x64.zip`
   - auf GitHub: Repo HypeRate/SusRate › Releases › **v0.1.0** (oder später von CurseForge)
   - Zwischenstände: Actions › neuester „Build“ › Artefakt **SusRate** (enthält das ZIP, einmal mehr entpacken)
   - Nicht lokal ohne API-Key bauen: so ein ZIP kann sich nicht mit HypeRate verbinden
2. **Among-Us-Ordner öffnen:** Steam › Rechtsklick auf Among Us › Verwalten › Lokale Dateien durchsuchen.
   Tipp: Vorher den ganzen Ordner kopieren (z. B. „Among Us Modded“), dann bleibt das Original sauber.
3. **Alles aus dem ZIP in diesen Ordner kopieren**, direkt neben `Among Us.exe`.
   Das sind nur drei Dinge: der Ordner **`SusRate`**, `winhttp.dll` und `doorstop_config.ini`.
   (Die beiden Dateien muss der Loader direkt neben dem Spiel finden, alles andere steckt im Ordner.)

   **Update von der ersten Testversion:** vorher im Among-Us-Ordner löschen:
   `BepInEx`, `dotnet`, `.doorstop_version`, `changelog.txt`, `SusRate-INSTALL.txt`, `SusRate-LICENSE.txt`
   sowie das ZIP und den entpackten Ordner `SusRate-v0.1.0-x64`. Deine ID musst du danach einmal neu eingeben.
4. **Among Us starten** (bei Kopie: `Among Us.exe` im kopierten Ordner per Doppelklick).
   Der erste Start dauert 1–2 Minuten, ein schwarzes Konsolenfenster öffnet sich. Das ist normal.

## Test 1: Dein Puls und die UI (alleine)

1. Pulsuhr anlegen, HypeRate auf Uhr/Handy starten.
2. In Among Us: **Online › Spiel erstellen** (privat reicht).
3. Nach ca. 2 Sekunden in der Lobby öffnet sich das **SusRate-Fenster** (roter Kopf mit Herz).
   Oben rechts, links neben Sprechblase und Zahnrad, steht eine quadratische Kachel im Stil der Spielknöpfe mit grauem Herz und „?“.
4. Ins gelbe Feld **`Whoakewl`** tippen (Strg+V geht auch) und **CONNECT** klicken oder Enter drücken.
5. Der Punkt wird grün: „Connected  100 BPM“. Oben rechts schlägt das Herz jetzt rot im Takt deines Pulses, die Zahl steht auf dem Herz.
6. Fenster schließen: rotes X, Esc oder Klick daneben. Klick auf die Herz-Kachel oben rechts öffnet es wieder.
   Während das Fenster offen ist, ist der Hintergrund abgedunkelt; Klicks gehen nicht ans Spiel-Menü darunter.
7. Häkchen testen: „Show my heart rate top right“ aus → Herz-Kachel verschwindet → `/hr` im Chat öffnet das Fenster wieder, Häkchen wieder an.

Alternativ geht weiterhin `/hr Whoakewl` im Chat. SusRate merkt sich die ID.

## Test 2: Lügendetektor im Meeting (mind. 2 Spieler)

1. Ein zweiter PC (oder Freund) installiert SusRate genauso und gibt seine eigene ID ein.
2. Gemeinsame private Lobby, Spiel starten, Emergency Meeting drücken.
3. Direkt unter jedem Namen: schlagendes Herz, Puls (im gleichen Stil wie der Name) und rechts eine dünne grüne Puls-Kurve.
   Ohne Mod oder ohne Uhr: graues Herz und `--`.
4. Puls hochtreiben (z. B. ein paar Kniebeugen): steigt er in 10 Sekunden um 15+, werden Zahl und Kurve **rot**
   und um das ganze Namensschild **pulsiert ein roter Schein**.

## Was bitte zurückmelden

- Screenshots: SusRate-Fenster, Herz unten links, Meeting-Bildschirm
- Sitzt die Herz-Kachel sauber links neben den Spielknöpfen, gleich groß, in Lobby **und** im laufenden Spiel? Passt eine dreistellige Zahl?
- Liegt das SusRate-Fenster jetzt über dem Spiel-Menü (Game Settings offen lassen und testen)?
- Sitzen Herz, Zahl und Kurve gut unter dem Namen? Zu groß/klein, überlappt etwas? Ist der rote Schein sichtbar?
- Bei Problemen: die Datei `SusRate\BepInEx\LogOutput.log` aus dem Among-Us-Ordner

## Ohne Uhr testen

Im Among-Us-Ordner nichts eingeben, stattdessen in PowerShell:
`powershell -ExecutionPolicy Bypass -File tools\fake-heartrate.ps1` (aus dem Repo), dann Among Us starten.

## Wieder entfernen

Im Among-Us-Ordner löschen: den Ordner `SusRate`, `winhttp.dll` und `doorstop_config.ini`.
