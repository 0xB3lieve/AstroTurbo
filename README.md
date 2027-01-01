# AstroTurbo

**Astro's Playroom on Windows, 2.5 times faster on average than the port it is built on.** An unofficial port that runs from your
own dump of the game (PS5, `PPSA01325`, version `01.905.000`), based on
[PlayroomNative](https://github.com/KakaoXI/PlayroomNative) and
[AnyKyty](https://github.com/simnJS/AnyPS5/tree/AnyKyty).

- **60 or 120 FPS**, up to 4K, with DLSS on NVIDIA RTX cards. At 120 the game itself keeps the PS5's exact timing.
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

**120 FPS**: Graphics, *Frame rate limit*. The game still moves in the PS5's steps of 1/60 s, so jumps, slides and physics
are the same as at 60. After each step the engine draws one more full picture, moved ahead to the moment it is shown. Any
display works, but one below 120 Hz cannot show all of the pictures. 60 stays the default.
**DLSS** (NVIDIA RTX): Graphics, *Upscale type*. It needs one file from NVIDIA that may not be included; the launcher opens
NVIDIA's page and the folder to put it in.

**Already using PlayroomNative?** Unzip this into a new folder and convert again. To keep your progress, copy
`Output\anykyty\_sd_mem` from the old folder to the same place in the new one.

## What you need

| | |
|---|---|
| Windows | 10 or 11, 64-bit |
| GPU | NVIDIA GTX 16 series or any RTX, AMD Radeon RX 6000 or newer, Intel Arc (mesh shaders are required) |
| CPU | with AVX2; 6 cores or more recommended |
| Memory | 16 GB, 32 GB is better |

**Tested so far**: Ryzen 7 9800X3D, RTX 5090, Windows 11. On a Radeon RX 6900 XT the first level loads since v0.12.1;
before, the card stopped responding. **Longer play on AMD GPUs, and Intel GPUs, Intel CPUs and CPUs with fewer than 8 cores
have not been tested yet.** If you have one, [docs/TESTING.md](docs/TESTING.md) is a
20-minute test that helps a lot. **The 120 FPS mode** ran at the start of 37 levels; boss fights, cutscenes, speedrun
timers and levels played from start to finish still need testing.

## How much faster

Average fps at the start of nine levels on the same PC. **Before** is PlayroomNative v0.3.15-preview, **after** is
AstroTurbo. No frame limit and no frame generation; for playing the limit is 120.

### CPU only

At 640x360, so the GPU has little to do. In Hard Rain and Ball Rolling the GPU is still the limit even at this size, so
the CPU gain there is larger than shown.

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

### GPU only

At 5120x2880 with the game's own TAA: the fps the GPU could reach if the CPU never held it back (measured fps divided by
GPU usage). Beach speedrun was measured in 4K, because that level does not run at this test size.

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

### Input lag at 120 FPS

From the button press until the first picture that shows it is in the window, in milliseconds. Controller and display add
their own delay. **Before** is the 120 FPS setting of v0.9.1, **after** is v0.10.0, on the same PC. Average of one to three
runs with 10 to 12 presses each; runs differ by up to 3 ms.

| Level | Input | Before | After |
|---|---|---|---|
| GPU Jungle | Camera | 53 | 15 |
| GPU Jungle | Walking | 61 | 32 |
| GPU Jungle | Jumping | 52 | 16 |
| Cooling Springs | Camera | 52 | 13 |
| Cooling Springs | Walking | 63 | 28 |
| Cooling Springs | Jumping | 54 | 14 |

## Main optimizations

No setting, resolution or effect was lowered.

**CPU: draw calls**

- **Fast draw path for 99.6% of all draws** (counted over 38 level starts). For every shader the engine works out once
  which pointers, constants and descriptors it reads, so a draw only does those few loads instead of resolving its whole
  resource state. Draws with vertex buffers, mesh shader draws and particles now take this path too, and so do nearly all
  draws with DLSS on, which used to send every draw down the slow path.
- **Draw state reuse.** The state hash leaves out values that change all the time without affecting the setup, such as
  fast clear colors and the user data address, so consecutive draws find their state again.
- **Draws resolved ahead.** A second thread looks up the buffers and descriptors of coming draws. Generation counters tell
  the draw thread whether a result is still valid, and the data of the next draws is prefetched into the CPU cache.
- **Batched uploads.** Per-draw data is written to normal cached memory, and a copy thread moves it into write-combined
  GPU memory in larger blocks. Small buffers on the same memory page share one copy.

**CPU: threads**

- **Real thread waits.** On Windows, libc++ implements `std::atomic::wait` by polling with sleeps of up to 8 ms. It now
  uses `WaitOnAddress`, and `std::shared_mutex` became an SRW lock.
- **Reserved cores.** The draw thread and the game's main thread each get a physical core through Windows CPU sets, with
  all other threads of the game kept off. Active from 8 cores, or from 6 cores with SMT.
- **Yield fix.** A waiting game thread fell into `Sleep(1)`, which takes 1-2 ms, after 512 yields. Now that only happens
  after 4 ms without work.
- **Job threads.** The game's TBB pool is fixed at 12 threads for the PS5. On CPUs with fewer cores it now
  gets one per core, at least four.

**CPU: the game's own code**, replaced in memory when the game starts

- **Physics broadphase** (Sony PhysicsEffects). The search for overlapping bounding boxes is rewritten in AVX2: it tests
  four pairs of tree nodes at once, only follows those that overlap, and splits large trees over the job threads.
- **Collision loop.** Pairs were divided into fixed blocks, four per thread, so most threads waited for the slowest block.
  Threads now take two pairs at a time from a shared counter.
- **Draw lists.** Two `mfence` instructions per visible object are gone, and counters in the same cache line are updated
  together.
- **Per-frame allocator.** The shared counter's cache line is fetched for writing right away instead of travelling between
  cores twice. Ray tracing BVH builds take larger pieces and divide them locally.
- **Original AMD instructions.** 4,871 places where `vrcpps`, `vrsqrtps` and `vrsqrtss` had been replaced for Intel CPUs run
  the PS5's own instructions again on AMD CPUs.

**120 FPS**

- **Extra pictures, not extra steps.** The game runs its own 1/60 s steps. Between two of them its last state is drawn a
  second time: the newest controller input turns the camera and moves Astro with the game's own movement code, his next pose
  comes from the game's own animation clips, and everything else moves along its current speed, limited for each bone. All
  changed values are put back before the next step.
- **Not frame generation.** Every picture is fully rendered from the 3D scene with its own motion vectors for TAA and DLSS.
  Nothing is blended from finished pictures, and no picture waits for the next one.
- **Steps start as late as they can.** The engine measures how long a picture needs until the GPU has finished it and
  starts each step just in time, so the controller is read late and no finished picture waits in line.
- **Slower PCs.** When there is no time for 120, fewer steps get an extra picture (105, 100, 90, 80, 75 or 60 per second).
  Below 60, steps are calculated without being drawn, so the game keeps its speed.

**GPU**

- **Indexed register reads.** Shaders that pick a register by index were translated into a chain of selects over every
  register it could be, up to 245. The translator now works out the reachable range, tests the likely registers first, puts
  the rest behind a rarely taken branch, and turns lists that a loop only reads into arrays.
- **Constants and buffers.** Reads that the draw guarantees to be in range have no bounds check, and other buffer words use
  a select instead of a branch each. With the change above, CPU Plaza's lighting shader went from 5.99 to 1.58 ms in native
  4K, and GPU Jungle's main and shadow passes take about half the time.
- **Fewer render pass breaks.** Uploads found inside a pass are moved in front of it, depth images stay in a layout that
  allows testing and sampling, and consecutive barriers are merged.
- **Less compute and read-back.** Compute jobs that only fill an image became clears. Ray tracing is not prepared for jobs
  without a scene, and only the results in use are copied back. The CPU waits for the exact bytes, not for whole pages.
- **Cheaper pixel shaders.** Texture usage counters are read without atomics, helper pixel masks are skipped where a group
  has no triangle edge, and atomic min/max loops stop once nothing changes.

**Stutter**

- **All 2,454 shaders before the first start.** They are read from your `eboot.bin`, translated and compiled as pipeline
  libraries (`VK_EXT_graphics_pipeline_library`). The first draw only links a finished vertex half and pixel half.
- **The engine's own shaders** for copies, clears, texture unpacking and DLSS input are compiled at the start and kept on disk.
- **Streaming on several cores.** Textures from 2 MB and buffers from 1 MB are split into pieces and copied in parallel. A
  texture that changed in one place only sends the changed rows.

**Build**

- **Graphics core:** clang 21, `-O3`, ThinLTO, AVX2 (`x86-64-v3`) and a profile recorded in the game (PGO).
- **System libraries:** GCC 15 for AVX2.

The code is in patches [`0022`](Source/anykyty-patches/0022-faster-graphics-core.patch) (graphics core, shaders),
[`0023`](Source/anykyty-patches/0023-faster-system-libraries.patch) (system libraries),
[`0024`](Source/anykyty-patches/0024-playroom-game-code.patch) (game code) and
[`0028`](Source/anykyty-patches/0028-120-fps-extra-pictures.patch) and
[`0030`](Source/anykyty-patches/0030-predicted-poses-from-animations-movement-log.patch) (120 FPS).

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
