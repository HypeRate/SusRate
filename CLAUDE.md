# SusRate – context for Claude

Among Us mod (BepInEx 6 IL2CPP, C#) that shows real heart rates from HypeRate: a heart tile in the HUD
and a "lie detector" on every name plate in meetings. Sister project of HypeRaid (WoW addon).
The user speaks German; answer in German.

## Build and test

- Build: `dotnet build src/SusRate/SusRate.csproj -c Release` (.NET SDK 8+). Add
  `-p:AmongUs="<game folder>\SusRate"` to copy the DLL into `SusRate\BepInEx\plugins` after the build.
- Package for CurseForge/releases: `tools/package.sh` (bash; on Windows via Git Bash) →
  `dist/SusRate-v<version>-x64.zip` with BepInEx be.785 win-x64.
- Package pins match the big mods (EHR): `AmongUs.GameLibs.Steam` 2026.9.29, `BepInEx.Unity.IL2CPP`
  6.0.0-be.735, `BepInEx.IL2CPP.MSBuild` 2.1.0-rc.1. Newer BepInEx packages break the interop generator.
- Game API names: check `~/.nuget/packages/amongus.gamelibs.steam/<ver>/build/Assembly-CSharp.dll`
  with System.Reflection.Metadata before using a field (e.g. `PlayerVoteArea.PlayerId`, not `TargetPlayerId`).
- In-game log: `<Among Us>\SusRate\BepInEx\LogOutput.log`. `Diag` logs each distinct UI error once with
  stack trace; the badge logs its layout (`[badge] layout: …`) and `[ui] sorting layer: …` at start.
- Stripped Unity APIs: `SortingLayer.layers` throws "Method unstripping failed" in game. Read sorting
  layers from existing renderers instead; check new Unity API calls in the log before relying on them.
- Sprites are drawn in code (`src/SusRate/UI/SpriteArt.cs`). Render them outside the game with
  `dotnet run --project tools/SpritePreview -- <outDir>`. Never use Innersloth artwork.

## HypeRate API key (secret)

- Never commit it. Locally: `hyperate-api-key.txt` in the repo root (git-ignored); CI: repository
  secret `HYPERATE_API_KEY`. MSBuild bakes it into the DLL as assembly metadata.
- Before every commit check: `git grep -q --cached -F "$(cat hyperate-api-key.txt)"` must find nothing.

## How it works

- Heart rate: `HypeRateClient` connects to `wss://app.hyperate.io/ws/<deviceId>?token=<key>`, joins
  `hr:<deviceId>`, reads `hr_update` (`payload.hr`), sends `{"event":"ping"}` every 15 s. The backend
  answers 401 on a bad key and sends no join reply, so an open socket counts as connected.
  Fallback: `%LOCALAPPDATA%\HypeRate\SusRate\heartrate.json` written by HypeRate Desktop (BRIDGE.md).
- Players set their ID in the SusRate panel (opens by itself in the first lobby) or with `/hr <ID>`.
- Sharing, main route (`Lobby`): on the HypeRate socket the client joins `lobby:<GameId>` with its
  player key (friend code / PUID / client id); the backend (HypeRate-2.0 `src/server/lobbies.js`,
  merged into its `main` as PR #1, deployed) sends members and forwards their `lobby_hr`. Works on official
  servers. Older backends ignore the join. Backend limits: one `hr:` topic per socket (`_hrJoined`),
  100 concurrent sockets per API key by default.
- Sharing, extra route: custom RPC 213 on `PlayerControl` every 2 s, only for players without a
  HypeRate connection (Desktop file only); logged once per room as `[rpc] room …`. Official Innersloth servers (`matchmaker*.among.us`) kick the sender of unknown RPCs
  ("You were kicked from the room"), so `Network.OnOfficialServer` blocks the RPC there.
- UI (all driven from `HudManager.Update` / `MeetingHud.Update` postfixes, no injected MonoBehaviours):
  - `HeartBadge`: square tile left of the game's top-right buttons (chat/settings/map), sized from
    their bounds, positioned in HUD-local space; BPM written on a beating heart.
  - `SettingsPanel`: ID input, CONNECT, status, toggles; dim backdrop with a PassiveButton that
    swallows clicks for the game's menus underneath.
  - `MeetingPatch`: above each name (the row below gets the voters' icons at the reveal) a heart,
    the BPM and a thin polygraph trace; spike (+15 BPM in
    10 s) turns them red and pulses a red glow around the plate.
- Package layout in the game folder: `winhttp.dll` + `doorstop_config.ini` (paths rewritten to
  `SusRate\…`) next to `Among Us.exe`, everything else in one `SusRate` folder.

## Current state (2026-11-29, v0.1.0 released)

- Verified in game (Windows, official server): loader, HypeRate connection, heart tile top right in
  the lobby (frame same height as the chat/settings group), panel above the Game Settings menu with
  clicks not reaching the menu underneath, no kick after connecting.
- Draw order: the game uses only the `Default` sorting layer and its menu shaders depth-test, so
  overlays must sit nearer the camera in z (the panel sits at camera z + near clip + 1); z also decides
  which PassiveButton gets a click (`DepthComparer`).
- Verified 2026-11-29: lobby sharing through the deployed HypeRate backend on an official server, two
  players' BPM and traces on the meeting plates (4-player meeting).
- Verified 2026-11-29 with two testers: heart tile stays across several rounds and lobbies (it used
  to give up after the third HUD rebuild), detector row above the name clear of the vote icons.
- Still to check in game: tile placement during a round (settings and map buttons), spike alarm and
  glow (+15 BPM within 10 s).
- v0.1.0 tagged; CI built the GitHub release (ZIP with API key + DLL), uploaded to CurseForge by
  hand. Release notes: CHANGELOG.md.
- Landing page `site/` (static, no build; Coolify → among-us.hyperate.io), built after the
  GD site. Download buttons link the versioned release ZIP
  (`releases/download/v0.1.0/SusRate-v0.1.0-x64.zip`): on every release bump all `0.1.0` in
  `site/` (links, JSON-LD, About, `llms.txt`, `ai/*.json`). GEO files: `robots.txt`, `sitemap.xml`,
  `llms.txt`, `.well-known/ai.txt`, `ai/*.json`; the FAQ in JSON-LD, llms.txt and `ai/faq.json`
  repeats the page FAQ, keep them in sync. Umami uses the GD
  site's website id; the tracked URL `among-us.hyperate.io` tells them apart.
- CurseForge page is live: https://www.curseforge.com/among-us/all-mods/susrate-real-heart-rate-in-meetings
- Texts, logo and screenshots for the CurseForge page: CURSEFORGE.md, `docs/curseforge/`.
  German test guide: TESTANLEITUNG.md.
