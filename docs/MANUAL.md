# Manual

Everything the [README](../README.md) leaves out: settings, controls, packed dumps and known issues.

## The launcher

`AstroTurbo.exe` is a full-window launcher with a sidebar, in **English, Italian, Russian, French,
Spanish and German** (follows Windows, or pick one at the bottom of the sidebar). It opens in a window or **full screen** (F11,
remembered; RecompLauncher's Big Picture mode opens it full screen). The background is your own game's art, read at run
time from your converted game or dump (`sce_sys\pic1.png`): no game art is part of the program or the package. The
settings live in `PlayroomNative.settings.json` beside it, a JSON file you can also edit:

| Section | Settings |
|---|---|
| Play | **Play**, dump folder or `.zar`, Convert / Update, Saves, Logs, **Prepare shaders** (does now what the first start, and the first one after a graphics driver update, do on their own), your graphics card and what it can do (DLSS, GTX mode), Xbox controller tips |
| Graphics | resolution (follow the display, 1080p, 1440p, 4K or any `WIDTHxHEIGHT`), aspect ratio (16:9, 16:10, 21:9, 21:10), window / fullscreen / borderless, frame rate (60, 120 or 30), VSync, upscale type (game TAA or DLSS on NVIDIA RTX), DLSS mode, output filter (FSR 1, CMAA2, sharpening), HDR, stretch, NVIDIA DLSS indicator switch |
| Audio | volume, speakers or headphones, silence while another window is in front, volume of the controller's own speaker, microphone |
| Controls | Xbox / other pads (Back + sticks for tilt and touchpad), player 1 = last used controller, adaptive trigger strength, vibration and Xbox pad haptics (sliders), tilt angle, mouse camera speed, touchpad swipe with the mouse (free cursor, or a held key), mouse tilt and its strength |
| Advanced | game language, performance overlay, shader-compiling mode, GPU, hardware ray tracing (kept off on GTX 16 cards, off by default on AMD Radeon; off skips the game's ray tracing, so some reflections go missing), "Compiling shaders" notice, frame-time recording |
| About | version, credits, links |

Command line and every option: [BUILD.md](../BUILD.md#launcher) (`--page <section>` opens a section).

**Frame rate limit 120 FPS** keeps the PS5's game timing: the game moves in steps of 1/60 s and the engine draws a second,
predicted picture after each one, with the newest controller input. Every display works, but one below 120 Hz cannot show
all of the pictures. A PC that cannot manage 120 draws fewer of them at the same game speed, as long as the processor
can calculate 60 steps a second. **Game timing** has no effect
there, so the launcher greys it out.

**Upscale type** defaults to **Game Original (TAA)**. Choose **DLSS** to select Quality, Balanced, Performance, or Ultra Performance. **Resolution** still controls the output size and **Output filter** retains the existing presentation filters.

**Aspect ratio** (Graphics) widens the picture for 21:9 and 21:10 displays and gives 16:10 displays a taller view: the game's camera is told the new shape, the window is stretched to the display, and the HUD, the menus and the map stay a centered 16:9. Use a window or full screen of the same shape (for example 3440 x 1440 for 21:9, 1920 x 1200 for 16:10). The scene is still drawn into a 16:9 picture (3840 x 2160 or 1920 x 1080) that is stretched, so on a very wide display it is a little softer sideways than a native render; the HUD centering also covers DLSS's replayed HUD (not tested yet). The first Play with a new ratio prepares and caches a matching executable, like a DLSS mode. Full-screen 2D screens (the title screen) stay a centered 16:9 picture with its edge colors extended. See [PATCHES.md](../PATCHES.md#aspect-ratio).

DLSS requires an NVIDIA RTX GPU and NVIDIA's `nvngx_dlss.dll`, which is not open source and is not in the package. When it is missing, Play opens [NVIDIA's page](https://github.com/NVIDIA/DLSS/tree/main/lib/Windows_x86_64/rel) and the folder it belongs in (`runtime\dlss`). Take the DLL from `rel`: the one from `dev` writes "DLSS SDK - DO NOT DISTRIBUTE" over the game, and the launcher warns about it. `KYTY_DLSS_FOLDER` names another folder. The launcher uses DLSS preset K; set `KYTY_DLSS_PRESET` to another letter to change it.

**The game needs a graphics card with mesh shaders**: NVIDIA GTX 16 series or any RTX, AMD Radeon RX 6000 or newer, or Intel Arc. Older cards (GTX 10 series and earlier, RX 400/500, Vega, RX 5000) cannot run it, and the launcher says so. **The processor needs AVX2** (with FMA, BMI1, BMI2, LZCNT and MOVBE), because the game runs the PS5's instructions directly: Intel 4th generation Core (Haswell, 2013) or newer, or any AMD Ryzen. Older processors, such as the Intel Core 2nd/3rd generation or Xeon E3 v1/v2, cannot run it, and the launcher says so. Only DLSS needs an RTX card. On other cards the DLSS choice is greyed out, the launcher says so in bold, and the game's own antialiasing is used. **AMD FSR 2 and 3**, for every graphics card, are coming soon. The first Play in each DLSS mode prepares and caches a matching executable. All modes use the same save folder.

A **"DLSS" text in a corner of the game** is NVIDIA's own DLSS indicator, not part of this port: it shows in every game when the indicator is turned on in Windows (NVIDIA app, NVIDIA Profile Inspector or DLSS Swapper set the registry value `ShowDlssIndicator` under `HKEY_LOCAL_MACHINE\SOFTWARE\NVIDIA Corporation\Global\NGXCore`). Turn it off where it was turned on, or set that value to `0`.

DLSS support is the work of [miomjon](https://github.com/miomjon/PlayroomNative-DLSS) (patches `0005`–`0007`). In AnyKyty, NVIDIA's DLSS runs on CUDA, which could not start once AnyKyty had reserved the PS5 address space; patch `0008` starts CUDA first, above the range the game maps at fixed addresses.

**Frame Generation** (NVIDIA DLSS-G through Streamline, from the same contribution) is not offered yet: in AnyKyty, NVIDIA's frame generation does not start (`NGX create feature failed 0xbad0000b`) and switches DLSS off with it. The code is kept; `PLAYROOM_FRAME_GENERATION_EXPERIMENTAL=1` lets a developer try it with a build made with `-StreamlineSdk` ([BUILD.md](../BUILD.md)).

## Controls

- **DualSense** works over USB and Bluetooth, including the built-in speaker and haptics. You can connect or
  reconnect a controller during play. With multiple controllers, the last one to connect or send a button
  press takes player 1. Set `ANYPS5_PAD_AUTO_ASSIGN=0` to keep fixed player assignments.
- **Motion (tilt)**: DualSense, DualShock 4 and Switch Pro have a motion sensor and use it. **Xbox controllers (One,
  Series, 360) and most other pads have none**, so tilting them does nothing: instead, **hold Back** (View / Select)
  **and push the right stick** the way you would tilt. The pad stays tilted as long as you hold the stick, and you can
  press L2 / R2 at the same time (zip lines, balancing). Mouse: turn on "Mouse also tilts the controller", capture the
  mouse (middle button or F7) and move it; it stays tilted until you move it back. "Strength" sets how far it tilts.
- **Touchpad on Xbox and other pads**: **Back** alone is the touchpad button. To swipe (the game shows a finger
  sliding on the touchpad), **hold Back and flick the left stick** in that direction: the finger starts in the middle
  of the touchpad and follows the stick; Astro does not walk meanwhile.
- **Vibration**: the launcher's "Vibration" slider scales every controller. On Xbox and other pads the DualSense's fine
  haptics reach the motors at the "Xbox pad haptics" percent (off by default, `ANYPS5_HAPTICS_RUMBLE`); the game's own
  rumble keeps the "Vibration" strength.
- **Adaptive triggers** (DualSense): "Trigger effects" in the launcher sets their strength like the PS5's own "Trigger
  Effect Intensity": Off, Weak (33%), **Medium (66%, the PS5's default)**, Strong (100%), set with a slider from 0 to 100. Before
  v0.3.0 every effect ran at full strength, harder than on a console. Off also works: the game still sees the trigger
  pulled through (gacha machine, minigun). A feedback or vibration trigger counts as pushing only once it moves (as
  KytyPS5 found, KytyPS5/KytyPS5#1132): before, gacha capsules did not break on R2.
- **Tilt angle**: how far Back + right stick or the mouse tilts at full deflection (10-90 degrees, default 45); lower is
  finer for balancing sections.
- **Microphone** (blowing in a few places; launcher, Audio): the DualSense's own while it is connected by USB, or else the
  Windows default. You can also choose another one (a headset, a webcam). One that is not plugged in when the game starts
  falls back to the Windows default. The DualSense's microphone does not work over Bluetooth.
- **Keyboard and mouse** (PC style):
  - WASD to move, Space to jump, left mouse button to punch.
  - Press the **middle mouse button** (or F7) to use the mouse as the camera.
  - With the cursor free, hold the left mouse button and drag to swipe the touchpad. With the mouse captured, hold
    **Left Alt** (the launcher's "Touchpad key") and move the mouse.
  - F11 for fullscreen, F10 for the performance overlay.
  - Full table: [BUILD.md](../BUILD.md#keyboard-and-mouse).

## Sound

- **Volume** (launcher, Audio) covers music, voices and effects. While playing: F5 quieter, F6 louder, F8 mute.
- **Speakers or headphones**: the Windows default, or a device of your choice. While that one is missing, the game plays on
  the Windows default.
- **Controller's speaker**: 0 to 200% for the sounds that come from the DualSense itself; loud ones can distort above 100%.
  With other controllers these sounds play on your speakers, at this volume.

## Dumps packed as .zar

A [ZArchive](https://github.com/Exzap/ZArchive) (`.zar`) of the dump folder takes about 13 GB instead of more than
30 GB. Two forms work:

- **One `.zar` of the whole dump folder**, with `eboot.bin` at the top of the archive. Choose it with **.zar...** in
  the launcher, or pass `--prepare --game <file.zar>`.
- **A dump folder** with `eboot.bin`, `sce_module\` and `sce_sys\` loose, and the rest of the data in a `.zar` beside
  them, for example `app0.zar`. This form also works from RecompLauncher, which asks for a folder.

The conversion copies `eboot.bin`, `sce_module` and `sce_sys` out of the archive. It then places the archive beside
the game as `Output\anykyty\app0.zar`, which AnyKyty reads directly. Where the archive is, matters:

- **Same drive as the launcher**: a hard link, with no copy and no extra space.
- **Another drive**: a symbolic link, which needs Windows' developer mode; otherwise the archive is copied. Putting
  the launcher on the same drive as the archive avoids the copy.

## What this is (and is not)

AnyKyty takes the game's original x86-64 code (`eboot.bin` and its bundled modules) and **relinks** it into a native
Windows executable, `AstroPlayroom.exe`. The game code runs directly on the CPU, with no CPU emulation. It still
depends on a **compatibility runtime**: AnyKyty's reimplementations of the PS5 system libraries (kernel, libc, pad,
audio, save data, …) and the Kyty graphics core, which translates the PS5 GPU command stream to Vulkan. So this is
**not** a source port or a full static recompilation of the game.

On top of a pinned AnyKyty, this project adds:

- **Game patches** applied while relinking ([PATCHES.md](../PATCHES.md)): a real-time timestep and physics assert
  handling.
- **A reworked engine**: see [PERFORMANCE.md](PERFORMANCE.md) and the [engine patches](../PATCHES.md#engine-patches-anykyty).
- **The launcher**, including a conversion without Python: a C# port of AnyKyty's `unwrap_self.py`, checked byte for
  byte against the original.
- **The release package** and its [RecompLauncher](https://recomplauncher.com) manifest.
- **Build, install and analysis scripts.**

## Known issues

- **120 FPS is the highest rate offered.** Every second picture is a prediction of where things are 1/120 s after the
  game's last step. When something changes its direction all at once, that one picture can show it beside its real
  way, mostly by less than a centimetre, rarely by a few. The game itself is not affected; choose 60 FPS if you notice it. Boss fights, cutscenes, speedrun
  timers and levels played from start to finish have not been tested at 120 FPS yet.
- **Memory use looks high** (17-21 GB in Task Manager): most of it is the PS5's 16 GB of shared memory, mapped as one
  block, and game files mapped from disk. Windows can page that out. The game's own memory is about 7 GB.
- **Clouds on AMD Radeon cards** can look flat and jagged. This comes from the base project; see its issues.
- **Hardware ray tracing** is off by default on AMD Radeon cards, because a driver failed to start with it.
- **NVIDIA Frame Generation** does not start in AnyKyty yet and is not offered.
- **Xbox PC app, "We couldn't browse for those files"**: right-click the zip before extracting, Properties, **Unblock**,
  and keep the folder outside `Downloads`.
- Only game version `01.905.000` is supported.
