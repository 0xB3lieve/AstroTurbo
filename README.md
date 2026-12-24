# AstroTurbo

**Astro's Playroom on Windows, 2.5 times faster on average than the port it is built on.** An unofficial port that runs from your
own dump of the game (PS5, `PPSA01325`, version `01.905.000`), based on
[PlayroomNative](https://github.com/KakaoXI/PlayroomNative) and
[AnyKyty](https://github.com/simnJS/AnyPS5/tree/AnyKyty).

- **60 or 120 FPS**, up to 4K, with DLSS on NVIDIA RTX cards.
- **No shader stutter**: all 2,454 shaders of the game are prepared before the first start.
- **Nothing lowered**: same picture, same effects, same settings as before.

> **No game files are included**, neither here nor in the releases. You need your own legally obtained, decrypted dump: a
> folder with `eboot.bin` and `sce_sys`. Not affiliated with or endorsed by Sony Interactive Entertainment or Team ASOBI.

## Install

1. Download **`AstroTurbo-<version>-Windows-x64.zip`** from the
   [latest release](https://github.com/0xB3lieve/AstroTurbo/releases/latest) and unzip it anywhere.
2. Start **`AstroTurbo.exe`**, choose the folder of your dump and press **Convert**. It takes under a minute, only reads
   the dump, and links the game data instead of copying it.
3. Press **Play**. The first start prepares all shaders on its own, a minute and 40 seconds on the test PC; later starts take seconds.

After a graphics driver update the next start prepares the shaders once more, also on its own. **Prepare shaders** in the
launcher does it whenever you like, without starting the game.

**120 FPS**: Graphics, *Frame rate limit*. Needs a display with 120 Hz or more.
**DLSS** (NVIDIA RTX): Graphics, *Upscale type*. It needs one file from NVIDIA that may not be included; the launcher opens
NVIDIA's page and the folder to put it in.

**Already using PlayroomNative?** Unzip this into a new folder and convert again. To keep your progress, copy
`Output\anykyty\_sd_mem` from the old folder to the same place in the new one.

## What you need

| | |
|---|---|
| Windows | 10 or 11, 64-bit |
| Graphics card | NVIDIA GTX 16 series or any RTX, AMD Radeon RX 6000 or newer, Intel Arc (mesh shaders are required) |
| Processor | with AVX2; 6 cores or more recommended |
| Memory | 16 GB, 32 GB is better |

**Tested so far on one PC**: Ryzen 7 9800X3D, RTX 5090, Windows 11. **AMD and Intel graphics cards, Intel processors and
processors with fewer than 8 cores have not been tested yet.** If you have one, [docs/TESTING.md](docs/TESTING.md) is a
20-minute test that helps a lot.

## How much faster

Average fps at the start of nine levels on the same PC. **Before** is PlayroomNative v0.3.15-preview, **after** is
AstroTurbo. No frame limit and no frame generation; for playing the limit is 120.

### Processor only

At 640x360, so the graphics card has little to do. In Hard Rain and Ball Rolling the card is still the limit even at this
size, so the processor gain there is larger than shown.

| Level | Before | After | Gain |
|---|---|---|---|
| GPU Jungle | 63 | 239 | 3.8x |
| Jetpack | 80 | 273 | 3.4x |
| CPU Plaza | 101 | 306 | 3.0x |
| Cooling Springs | 114 | 274 | 2.4x |
| Beach | 120 | 337 | 2.8x |
| Weather | 81 | 303 | 3.7x |
| Beach speedrun | 83 | 254 | 3.1x |
| Hard Rain speedrun | 168 | 364 | 2.2x |
| Ball Rolling, area 5 | 366 | 564 | 1.5x |
| **Average** | | | **2.9x** |

### Graphics card only

At 5120x2880 with the game's own TAA: the fps the graphics card could reach if the
processor never held it back (measured fps divided by how busy the card was). Beach speedrun was measured in 4K,
because that level does not run at this test size.

| Level | Before | After | Gain |
|---|---|---|---|
| GPU Jungle | 101 | 168 | 1.7x |
| Jetpack | 95 | 201 | 2.1x |
| CPU Plaza | 63 | 149 | 2.4x |
| Cooling Springs | 115 | 173 | 1.5x |
| Beach | 113 | 172 | 1.5x |
| Weather | 112 | 202 | 1.8x |
| Beach speedrun (4K) | 176 | 322 | 1.8x |
| Hard Rain speedrun | 99 | 148 | 1.5x |
| Ball Rolling, area 5 | 102 | 162 | 1.6x |
| **Average** | | | **1.8x** |

Normal play in 4K with TAA is **2.5x** faster on average: [docs/PERFORMANCE.md](docs/PERFORMANCE.md).

## Main optimizations

No setting, resolution or effect was lowered.

**Processor**

- **Fewer steps per draw.** Nearly all draws take a short path, are prepared ahead on another thread and reuse what did
  not change.
- **Uploads in large blocks** instead of many small ones.
- **No waiting around.** Threads wake up at once, and the two busiest ones have a processor core of their own.
- **Faster game code.** The physics search, the collision loop, the draw lists and the per-frame memory have faster
  replacements.
- **Original instructions on AMD processors** instead of the versions converted for Intel.
- **Better compiled.** The graphics core is built with clang, link-time optimization and a profile recorded in the game,
  the system libraries with a newer compiler setup.

**Graphics card**

- **Faster shaders.** The heavy lighting, foliage and shadow shaders read their data directly instead of searching for it.
- **Fewer interruptions** while a picture is drawn, and less data read back from the card.
- **DLSS without a detour.** Nearly all draws keep the short path when DLSS is on.

**Stutter**

- **All 2,454 shaders** are taken from your game files and prepared before the first start.
- **Faster texture copies** while a level loads its next part.

## More

- [Manual](docs/MANUAL.md): all settings, controllers, keyboard and mouse, `.zar` dumps, known issues
- [Building from source](BUILD.md): `install.bat` does everything
- [Patches](PATCHES.md): every change to the game and to the engine
- [Changelog](CHANGELOG.md)

## Credits

- [KakaoXI](https://github.com/KakaoXI/PlayroomNative) and contributors: PlayroomNative, the launcher and the game patches
- [miomjon](https://github.com/miomjon/PlayroomNative-DLSS): DLSS, DualSense speaker, controller hot-plug
- [simnJS](https://github.com/simnJS/AnyPS5) and contributors (among them klosixgaming-arch, fogydes and gurtgg, whose newer
  work is used here): AnyKyty
- [boykopovar](https://github.com/boykopovar/AnyPS5) and contributors: AnyPS5
- [KytyPS5](https://github.com/KytyPS5/KytyPS5), InoriRus and contributors: the Kyty graphics core
- [yugendren](https://github.com/Yugendren/Kestrel): game speed at any frame rate
- Noto Sans fonts: SIL Open Font License 1.1

License: GPL-2.0-only ([LICENSE](LICENSE)). All components and their licenses: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
