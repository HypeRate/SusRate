# Bridge: HypeRate Desktop → SusRate

SusRate normally gets the heart rate straight from the HypeRate backend (the player types
`/hr <ID>` once). As a fallback, and for HypeRate Desktop users who should not have to type an ID,
HypeRate Desktop can write the current value into a small file that the mod reads once a second.
When the direct connection has a fresh value, it wins. Same idea as HypeRaid
for World of Warcraft, only simpler: a .NET mod is allowed to read files.

## The file

| | |
| --- | --- |
| Path (Windows) | `%LOCALAPPDATA%\HypeRate\SusRate\heartrate.json` |
| Content | `{"bpm":92,"ts":1764081234567}` |
| `bpm` | whole number, current heart rate |
| `ts` | Unix time in milliseconds when the value was measured |

Rules for the writer:

- Write about once a second, **atomically** (write `heartrate.json.<id>.tmp`, then rename over the
  file), so the mod never reads half a file.
- If there is no heart rate (device disconnected), stop writing. SusRate treats values older than
  ten seconds as "no heart rate" and shows `-- BPM`.
- The path can be changed in the mod's config (`BepInEx/config/io.hyperate.susrate.cfg`,
  `[HeartRate] File`) in case the Desktop setting points somewhere else.

## Sketch for HypeRate Desktop

A new integration next to `src/games/wow/hyperaid.js`, roughly:

```js
const fs = require('node:fs/promises');
const path = require('node:path');
const { randomUUID } = require('node:crypto');

const FILE = path.join(process.env.LOCALAPPDATA || '', 'HypeRate', 'SusRate', 'heartrate.json');

async function writeHeartRate(bpm) {
  await fs.mkdir(path.dirname(FILE), { recursive: true });
  const temp = `${FILE}.${randomUUID()}.tmp`;
  try {
    await fs.writeFile(temp, JSON.stringify({ bpm, ts: Date.now() }), { flag: 'wx' });
    await fs.rename(temp, FILE);
  } finally {
    await fs.rm(temp, { force: true });
  }
}
```

Later the same integration can install or update the mod (BepInEx + `SusRate.dll` into the Among Us
folder), like "Install or update HypeRaid" does for WoW.

## Between players

Main route, works on every server: the HypeRate backend's lobby topic (HypeRate-2.0,
`src/server/lobbies.js`, documented in its `WEBSOCKET_API.md`). On the socket it already has open for
its own device, each SusRate client joins `lobby:<GameId>` with its player key (friend code, else PUID,
else client id) and `share` from the panel toggle. The backend sends the member list and forwards every
sharing member's heart rate as `lobby_hr`; the mod matches player keys to the players in the room.

Extra route for players without a HypeRate connection (only the HypeRate Desktop file): a custom RPC
(call id `213`) on `PlayerControl` every two seconds: one byte protocol version (`1`), then the BPM as a
packed int. Players without the mod ignore it. Never sent on official Innersloth servers, whose
anti-cheat kicks for unknown RPCs.
