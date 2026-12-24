# Performance

Average fps at the start of each level. **Before** is PlayroomNative v0.3.15-preview, **after** is AstroTurbo, both on
the same PC: Ryzen 7 9800X3D, RTX 5090, Windows 11. No frame limit, no frame generation. Runs differ by 1-5%.

Above 120 fps the game itself would run too fast, so these numbers show headroom. For playing, the limit is 120.

## Processor only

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

## Graphics card only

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

## Normal play in 4K

With the game's own TAA.

| Level | Before | After | Gain |
|---|---|---|---|
| GPU Jungle | 63 | 222 | 3.5x |
| Jetpack | 79 | 245 | 3.1x |
| CPU Plaza | 92 | 192 | 2.1x |
| Cooling Springs | 114 | 231 | 2.0x |
| Beach | 117 | 239 | 2.0x |
| Weather | 78 | 254 | 3.2x |
| Beach speedrun | 81 | 258 | 3.2x |
| Hard Rain speedrun | 125 | 196 | 1.6x |
| Ball Rolling, area 5 | 146 | 226 | 1.5x |
| **Average** | | | **2.5x** |

## What was changed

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

## Checks

- The rewritten physics search gives the same result as the game's own code: more than 145,000 searches, no difference.
- Pictures of nine levels were compared by eye with the original: no visible difference.
- In 35 level starts with an empty driver cache no frame waited for a shader of the game.
- Not tested: a long play session, AMD and Intel graphics cards, Intel processors.
