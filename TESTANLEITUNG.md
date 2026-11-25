# SusRate testen (Windows-PC mit Among Us)

## Vorbereitung (einmalig, ca. 5 Minuten)

1. **ZIP holen:** `SusRate-v0.1.0-x64.zip`
   - entweder vom Mac: `dist/SusRate-v0.1.0-x64.zip` in diesem Ordner
   - oder auf GitHub: Repo HypeRate/SusRate › Actions › neuester „Build“ › Artefakt **SusRate**
     (enthält das ZIP, einmal mehr entpacken)
2. **Among-Us-Ordner öffnen:** Steam › Rechtsklick auf Among Us › Verwalten › Lokale Dateien durchsuchen.
   Tipp: Vorher den ganzen Ordner kopieren (z. B. „Among Us Modded“), dann bleibt das Original sauber.
3. **Alles aus dem ZIP in diesen Ordner kopieren**, direkt neben `Among Us.exe`.
   Danach liegen dort u. a. `BepInEx/`, `dotnet/`, `winhttp.dll`, `doorstop_config.ini`.
4. **Among Us starten** (bei Kopie: `Among Us.exe` im kopierten Ordner per Doppelklick).
   Der erste Start dauert 1–2 Minuten, ein schwarzes Konsolenfenster öffnet sich. Das ist normal.

## Test 1: Dein Puls und die UI (alleine)

1. Pulsuhr anlegen, HypeRate auf Uhr/Handy starten.
2. In Among Us: **Online › Spiel erstellen** (privat reicht).
3. Nach ca. 2 Sekunden in der Lobby öffnet sich das **SusRate-Fenster** (roter Kopf mit Herz).
   Unten links steht ein graues Herz mit „SET UP“.
4. Ins gelbe Feld **`Whoakewl`** tippen (Strg+V geht auch) und **CONNECT** klicken oder Enter drücken.
5. Der Punkt wird grün: „Connected  100 BPM“. Unten links schlägt das Herz jetzt rot im Takt deines Pulses.
6. Fenster schließen: rotes X, Esc oder Klick daneben. Klick aufs Herz unten links öffnet es wieder.
7. Häkchen testen: „Show the heart badge on screen“ aus → Herz unten links verschwindet → `/hr` im Chat öffnet das Fenster wieder, Häkchen wieder an.

Alternativ geht weiterhin `/hr Whoakewl` im Chat. SusRate merkt sich die ID.

## Test 2: Lügendetektor im Meeting (mind. 2 Spieler)

1. Ein zweiter PC (oder Freund) installiert SusRate genauso und gibt seine eigene ID ein.
2. Gemeinsame private Lobby, Spiel starten, Emergency Meeting drücken.
3. Unter jedem Namen steht eine dunkle Plakette: schlagendes Herz, Puls und rechts eine kleine grüne Puls-Kurve (Polygraph).
   Ohne Mod oder ohne Uhr: graues Herz und „NO DATA“.
4. Puls hochtreiben (z. B. ein paar Kniebeugen): steigt er in 10 Sekunden um 15+, wird die Plakette **rot**, die Kurve **gelb**,
   hinter der Zahl steht ein **!** und die Plakette **zittert**.

## Was bitte zurückmelden

- Screenshots: SusRate-Fenster, Herz unten links, Meeting-Bildschirm
- Überlappt das Herz unten links etwas vom Spiel (z. B. Knöpfe)?
- Sitzt die Plakette im Meeting gut unter dem Namen, ist sie zu groß/klein, überlappt sie etwas?
- Bei Problemen: die Datei `BepInEx/LogOutput.log` aus dem Among-Us-Ordner

## Ohne Uhr testen

Im Among-Us-Ordner nichts eingeben, stattdessen in PowerShell:
`powershell -ExecutionPolicy Bypass -File tools\fake-heartrate.ps1` (aus dem Repo), dann Among Us starten.

## Wieder entfernen

Im Among-Us-Ordner löschen: `BepInEx`, `dotnet`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`.
