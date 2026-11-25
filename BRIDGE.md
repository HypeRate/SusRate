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

Each SusRate client sends its own BPM every two seconds as a custom RPC (call id `213`) on its
`PlayerControl`: one byte protocol version (`1`), then the BPM as a packed int. Players without the
mod ignore the call.
