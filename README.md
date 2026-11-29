# SusRate

**Your real heart rate in Among Us, powered by [HypeRate](https://www.hyperate.io/).**

Website: [among-us.hyperate.io](https://among-us.hyperate.io/) · [CurseForge](https://www.curseforge.com/among-us/all-mods/susrate-real-heart-rate-in-meetings)

In every meeting you see the real heart rate of each player right above their name. Someone says they were
in Electrical, but their pulse jumps 20 beats? Now you know who to vote for.

> Fan-made mod, not affiliated with Innersloth LLC. Among Us is a trademark of Innersloth LLC.

![Voting results with heart, BPM and polygraph trace on each name plate](docs/curseforge/0-lie-detector-closeup.jpg)

## Features (version 0.1.0)

- **Heart tile** in the top-right corner, next to the game's chat and settings buttons and in their
  style: a heart beating at your real BPM. Click it to open the SusRate panel.
- **SusRate panel** in the Among Us look: enter your HypeRate ID, see the connection, switch sharing
  and the badge. Opens by itself the first time you enter a lobby without an ID.
- **Lie detector in meetings:** right on every name plate, above the name, a heart beating at that
  player's BPM, the number and a thin polygraph trace of the last 20 seconds
- **Spike:** if someone's heart rate rises by 15+ BPM within ten seconds, number and trace turn red
  and a soft red glow pulses around their plate
- **Privacy:** switch off sharing in the panel, then only you see your heart rate
- Players without SusRate or without a heart rate show `-- BPM` and play as usual
- **Works on the official servers:** heart rates travel through HypeRate, not through the game

| | |
| --- | --- |
| ![Meeting](docs/curseforge/1-meeting-lie-detector.jpg) | ![SusRate panel](docs/curseforge/3-settings-panel.jpg) |
| ![Heart tile in the lobby](docs/curseforge/4-lobby-heart-tile.jpg) | ![Heart tile during a round](docs/curseforge/5-heart-tile-in-round.jpg) |

## What you need

- Among Us on PC (Steam or Epic). Phone and console versions cannot load mods.
- [BepInEx 6 IL2CPP (win-x64, be.785)](https://builds.bepinex.dev/projects/bepinex_be): already included in the release ZIP
- [HypeRate](https://www.hyperate.io/) on your smartwatch, phone or chest strap, and your HypeRate ID.
  No extra program on the PC: SusRate connects to HypeRate directly.
  (Users of [HypeRate Desktop](https://github.com/alexholzreiter/HypeRate-Desktop-V2/releases/latest)
  can also hand the heart rate over locally, see [BRIDGE.md](BRIDGE.md).)
- **Everyone who should see heart rates needs SusRate.** Best in a private lobby with friends.

## Install

1. Download the ZIP from [CurseForge](https://www.curseforge.com/among-us/all-mods/susrate-real-heart-rate-in-meetings) or the
   [latest release](../../releases/latest) (`SusRate-v…-x64.zip`). BepInEx is already inside.
2. Unpack everything into your Among Us folder, next to `Among Us.exe`
   (Steam: right-click Among Us › Manage › Browse local files). That is one `SusRate` folder plus
   `winhttp.dll` and `doorstop_config.ini`, which the loader needs next to the game.
3. Start Among Us; the first start takes a minute or two.
4. In the first lobby the SusRate panel opens: type your HypeRate ID and click **CONNECT**.
   SusRate remembers it. (Typing `/hr YOUR-ID` in the chat works too.)

Already using BepInEx for other mods? Then only copy `SusRate/BepInEx/plugins/SusRate.dll` into your
existing `BepInEx/plugins` folder.

To uninstall, delete the `SusRate` folder, `winhttp.dll` and `doorstop_config.ini`.

## Settings

After the first start you find `SusRate/BepInEx/config/io.hyperate.susrate.cfg`:

| Setting | Default | |
| --- | --- | --- |
| `[HypeRate] DeviceId` | empty | Your HypeRate ID (set it with `/hr` in the chat) |
| `[HypeRate] ApiKey` | empty | Developers only: your own HypeRate API key |
| `[HeartRate] File` | `%LOCALAPPDATA%\HypeRate\SusRate\heartrate.json` | Fallback: where HypeRate Desktop writes the heart rate |
| `[Privacy] ShareHeartRate` | `true` | Send your heart rate to the other players |
| `[Display] ShowInHud` | `true` | Show the heart tile in the top-right corner |

## Chat commands

| Command | |
| --- | --- |
| `/hr abc123` | Save your HypeRate ID and connect |
| `/hr` | Open the SusRate panel |
| `/hr off` | Forget the ID |

These messages are never sent to the other players. If your account can only use quick chat, put
the ID into `[HypeRate] DeviceId` in the config file instead.

## Test without a watch

```powershell
powershell -ExecutionPolicy Bypass -File tools\fake-heartrate.ps1
```

writes a made-up heart rate around 78 BPM that jumps up every 30 seconds.

## Development

The sprites are drawn in code (`src/SusRate/UI/SpriteArt.cs`), no image files. To look at them
outside the game:

```bash
dotnet run --project tools/SpritePreview -- sprite-preview
```

## Build

The build needs a HypeRate API key, which is **never committed**. Put it into
`hyperate-api-key.txt` in the repository root (git-ignored) or into the environment variable
`HYPERATE_API_KEY`; in GitHub Actions it comes from the repository secret `HYPERATE_API_KEY`.
Without a key the build still works, but the direct connection is off (Desktop fallback only),
and `tools/package.sh` refuses to pack it (`ALLOW_NO_KEY=1` to force).

```bash
dotnet build src/SusRate/SusRate.csproj -c Release
```

The DLL lands in `src/SusRate/bin/Release/net6.0/`. With `-p:AmongUs="C:\path\to\Among Us"` it is
copied into the game's plugin folder right away. After an Among Us update, raise the version of
`AmongUs.GameLibs.Steam` in the `.csproj`.

`tools/package.sh` builds the drop-in ZIP (BepInEx + SusRate) into `dist/`. A GitHub Action does the same
on every push; a tag like `v0.1.0` creates a release with the ZIP and the DLL. Texts for the
CurseForge page are in [CURSEFORGE.md](CURSEFORGE.md).

## Website

`site/` is the landing page at https://among-us.hyperate.io/: one static `index.html` with
`assets/`, no build step (same setup as geometry-dash.hyperate.io). Coolify serves the folder as a
static site. Preview locally with `python3 -m http.server --directory site`. Its download buttons
point at the versioned release ZIP (`releases/download/v<version>/SusRate-v<version>-x64.zip`):
raise the version in those links with every release.

## Good to know

- Among Us updates can break mods until SusRate is rebuilt for the new version.
- Heart rates are shared through HypeRate's lobby channel, so SusRate works on the official servers
  (tested). Players who only use the HypeRate Desktop file are shared through a game message, which
  works on custom servers only (e.g. [Impostor](https://github.com/Impostor/Impostor)); the official
  servers kick senders of unknown messages, so SusRate never sends it there.

## Roadmap

- Heartbeat replay: everyone's heart rate over the whole round at the end screen
- Lobby options set by the host (always / only in meetings / only after the round)
- Records: highest heart rate as Impostor, at a kill, when ejected
- Pairing code instead of typing the ID
- Install and update from HypeRate Desktop

## License

[MIT](LICENSE)
