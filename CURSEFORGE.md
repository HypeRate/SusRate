# CurseForge listing

Texts and settings for https://www.curseforge.com/among-us (Mods). Upload the drop-in ZIP from
`tools/package.sh` (or from the GitHub release), not the bare DLL: every current Among Us mod on
CurseForge ships BepInEx inside the ZIP, so players only unpack it into the game folder.

## Project settings

| Field | Value |
| --- | --- |
| Name | SusRate – Real Heart Rate in Meetings |
| Summary (max. ~200 chars) | See the real heart rate of every player in Among Us meetings. Who's lying? Their pulse knows. Powered by HypeRate. |
| Main category | Miscellaneous |
| Further categories | GUIs |
| Game version (file) | Steam (and Epic, if offered) |
| Release type | Beta for 0.x, Release from 1.0 |
| License | MIT |
| Source | https://github.com/HypeRate/SusRate |
| Logo | `docs/curseforge/logo-400.png` (400×400, drawn from `SpriteArt`, no Innersloth artwork) |
| Screenshots | `docs/curseforge/0-…` to `5-…` in this order (in-game, window frame cropped, HypeRate ID pixelated) |

File name on upload: `SusRate v0.1.0 (x64 - Steam/Epic/MS Store)`, same pattern the big mods use.

## Description

```
❤️ SusRate shows the REAL heart rate of every player in Among Us, right in the meeting.

Someone swears they were in Electrical, but their pulse just jumped 20 beats?
Now you know who to vote for.

━━━━━━━━━━━━━━━━━━━━
✨ FEATURES
━━━━━━━━━━━━━━━━━━━━
❤️ A heart tile next to the chat button, beating at your real BPM
🧰 A SusRate panel in the Among Us look: enter your HypeRate ID once, done
🕵️ Lie detector: in every meeting each name plate shows a beating heart, the BPM and a live polygraph trace
⚡ Spike alarm: a jump of 15+ BPM in ten seconds turns it red and makes the plate glow
🔒 Privacy: switch sharing off and only you see your heart rate
👥 Players without a watch or without SusRate simply show "-- BPM"

━━━━━━━━━━━━━━━━━━━━
🛠️ INSTALL
━━━━━━━━━━━━━━━━━━━━
1. Download the ZIP and copy everything into your Among Us folder (next to "Among Us.exe"):
   one SusRate folder plus winhttp.dll and doorstop_config.ini
2. Start Among Us (the first start takes a minute or two)
3. Start HypeRate on your smartwatch or phone
4. In the first lobby the SusRate panel pops up: enter your HypeRate ID, click CONNECT.
   That's it: no extra program on your PC.

⚠️ Everyone who should see heart rates needs SusRate. Best in a private lobby with friends.
PC only (Steam, Epic, Microsoft Store).

❤️ HypeRate: https://www.hyperate.io/
🌐 Website: https://among-us.hyperate.io/
💻 Source code: https://github.com/HypeRate/SusRate

━━━━━━━━━━━━━━━━━━━━
⚙️ SETTINGS
━━━━━━━━━━━━━━━━━━━━
Among Us\SusRate\BepInEx\config\io.hyperate.susrate.cfg (created after the first start)
Uninstall: delete the SusRate folder, winhttp.dll and doorstop_config.ini
• /hr YOUR-ID, /hr (status), /hr off: in the chat, only you see them
• ShareHeartRate: send your BPM to the lobby (default: on)
• ShowInHud: show your BPM in the top corner (default: on)

━━━━━━━━━━━━━━━━━━━━
🧩 COMPATIBILITY
━━━━━━━━━━━━━━━━━━━━
Among Us 2026.9.29 (x64). Works next to other BepInEx mods that do not replace the meeting screen.

This mod is not affiliated with Among Us or Innersloth LLC, and the content contained therein is
not endorsed or otherwise sponsored by Innersloth LLC. Portions of the materials contained herein
are property of Innersloth LLC. © Innersloth LLC.
```

## Upload checklist

1. Raise `<Version>` in `src/SusRate/SusRate.csproj` (first upload: 0.1.0 as is)
2. Tag `v<version>` and push it; CI builds the ZIP with the API key from the repository secret
   and attaches it to the GitHub release. Upload that ZIP: a local build without
   `hyperate-api-key.txt` cannot connect to HypeRate (`tools/package.sh` refuses to pack it).
3. Raise the version on the website: `grep -rn 0.1.0 site/` lists every place (download links,
   JSON-LD, About text, `llms.txt`, `ai/*.json`); push and redeploy in Coolify
4. Test the ZIP once on a clean Among Us install
5. Upload it with changelog, game version "Steam", release type Beta
6. CurseForge reviews new projects by hand (usually 1–3 days) before the page goes live
