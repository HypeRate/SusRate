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
  stack trace; the badge logs its layout (`[badge] layout: …`) and `[ui] sorting layers: …` at start.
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
- Sharing: custom RPC 213 on `PlayerControl` every 2 s; players without the mod ignore it.
- UI (all driven from `HudManager.Update` / `MeetingHud.Update` postfixes, no injected MonoBehaviours):
  - `HeartBadge`: square tile left of the game's top-right buttons (chat/settings/map), sized from
    their bounds, positioned in HUD-local space; BPM written on a beating heart.
  - `SettingsPanel`: ID input, CONNECT, status, toggles; dim backdrop with a PassiveButton that
    swallows clicks for the game's menus underneath.
  - `MeetingPatch`: under each name a heart, the BPM and a thin polygraph trace; spike (+15 BPM in
    10 s) turns them red and pulses a red glow around the plate.
- Package layout in the game folder: `winhttp.dll` + `doorstop_config.ini` (paths rewritten to
  `SusRate\…`) next to `Among Us.exe`, everything else in one `SusRate` folder.

## Current state (2026-11-28)

- Verified in game: loader, HypeRate connection, BPM display (old bottom-left badge), panel input.
- Open bug: in the lobby the new heart tile showed only its grey frame (about 1×1 unit), without
  tile, heart and number, and it drifted with the camera. Fixed blind: HUD-local anchoring, scale
  compensation, error isolation, sorting layer of the HUD buttons instead of the last layer. Next step:
  test and read `LogOutput.log` (`[badge]`, `[ui]`, errors) to confirm the cause.
- Still to check in game: panel above the Game Settings menu, tile placement during a round (settings
  and map buttons), meeting lie detector with at least 4 players.
- Texts for the CurseForge page: CURSEFORGE.md. German test guide: TESTANLEITUNG.md.
