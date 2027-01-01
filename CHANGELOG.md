# Changelog

## v0.12.1 — 2027-01-01

- **Fixed: on AMD Radeon the game stopped with code 321 when the first level loaded.** Some pixel shaders never ended there
  and the graphics card stopped responding. Helper pixels (the ones beside a triangle's edge) are now handled by the driver
  on these cards, instead of by masks the engine rebuilt in the shader (patch `0031`, found and fixed by
  [MrVoshel](https://github.com/MrVoshel) on an RX 6900 XT). `KYTY_NATIVE_QUADS=0` switches it off. NVIDIA and Intel cards
  keep the way they had.
- The shaders are prepared once more at the first **Play** after the update.

## v0.12.0 — 2026-12-26

- **Smoother animations at 120 FPS.** Every second picture is a prediction, and Astro's pose in it could overshoot when a
  limb stopped or turned back. The engine now reads the game's own animation clips from your copy at the start (372 clips,
  0.1 s) and takes his next pose from them, checked for each bone against how he really moves. No bone goes further ahead
  than its last movement allows (patch `0030`). In 61 recorded pieces of play (50,439 predicted pictures):

  | Astro in the predicted pictures | v0.11.0 | v0.12.0 |
  |---|---|---|
  | a part of him more than 2 cm off its path | 1.23% | 0.05% |
  | largest distance from the path | 6.6 cm | 2.4 cm |

- **All other characters and objects** get the same limit for each bone, so an arm that turns back no longer overshoots with
  the body. In three recorded levels the largest errors (the worst picture in 1000) shrank by 11 to 18%.
- **Fixed: the 3-2-1 before a speedrun jumped at 120 FPS.** Each number shoots in and stops at once; one picture showed it 40 cm
  too far.
- **The log of a playthrough** (`KYTY_SLOW_LOG=<file>`) finds more: every bone of everything that moves is compared with its
  real path, from 10 pixels at 4K on. Astro's movements go to a second file (about 60 MB an hour), with which a fault can be
  played again without the game.

## v0.11.0 — 2026-12-26

- **Fixed: Astro flickered at 120 FPS while standing still.** The predicted poses of his body, scarf and attached objects
  (PSP, headset) shared one buffer that several threads wrote, so a picture could mix two poses. Every object now has its
  own (patch `0029`).
- **Fixed: the DualSense's microphone was always silent over USB.** The engine told the controller to mute it. The controller's
  microphone is now the default where the game asks you to blow; without one it is the Windows default. Not tested yet: how
  well the game notices real blowing.
- **New Audio page in the launcher:** volume, speakers or headphones, volume of the controller's own speaker (0-200%),
  microphone, and silence while another window is in front. The chosen output device had no effect before; when it is
  missing the game plays on the Windows default.
- **The launcher is sharp at every Windows scaling.** It was drawn at 100% and stretched. Lists and scrollbars are dark now.
- **More in the log of a playthrough** (`KYTY_SLOW_LOG=<file>`): flickers with a small picture, marks set by pressing both
  sticks (L3 + R3), gaps in the sound, freezes and memory use.

## v0.10.0 — 2026-12-25

- **120 FPS with the PS5's exact game timing.** The game used to take steps of 1/120 s at 120 FPS, which carried Astro
  further on slides. It now always moves in steps of 1/60 s, and the engine draws a second picture between two steps from a
  prediction with the newest controller input (patch `0028`). 60 stays the default.
- **Less input lag at 120 FPS**: camera and jumping about 15 ms instead of 50, walking about 30 instead of 60 (from the press
  until the picture is in the window).
- **Slower PCs keep the game's speed at 120 FPS**: they show fewer pictures instead.
- **Not tested yet at 120 FPS:** boss fights, cutscenes, speedrun timers and levels played from start to finish.
- **Corrected:** 120 FPS does not need a 120 Hz display. A slower one cannot show every picture, but the mode works.
- **Fixed:** the picture prepared for the window was never found and copied a second time for every frame.
- **Shorter hitch when a level loads large textures.**

## v0.9.1 — 2026-12-24

- **Fixed: Prepare shaders lost part of its work.** The engine writes the graphics driver's shader cache in the
  background, and the program closed before that was finished: `_PipelineCache` kept a `PPSA01325.bin.tmp` instead of
  `PPSA01325.bin`, and the next start had to build those programs again. Prepare shaders now waits until the caches
  are written (patch `0027`).

## v0.9.0 — 2026-12-24

First version of AstroTurbo, based on PlayroomNative v0.3.15-preview.

- **Much faster.** The graphics core, the system libraries and a few heavy pieces of the game's own code were reworked
  (patches `0022`–`0026`). Before and after: [docs/PERFORMANCE.md](docs/PERFORMANCE.md).
- **All shaders are prepared before the first start**, from your own dump, so none has to be prepared while you play.
  A new graphics driver needs them once more: the next start does that on its own. The new **Prepare shaders** button
  does it without starting the game.
- **120 FPS** in Graphics → Frame rate limit. "No limit (about 60)" was really 60 and is now called that.
- **DLSS uses preset K.** When NVIDIA's file is missing, Play opens the page to get it and the folder it belongs in.
- **Fixed:** a crash with DLSS Balanced in Weather and Ball Rolling.
- **Fixed:** closing the game could end with "engine error (code 321)", most often in the Beach speedrun.
- The release workflow only builds the package; it publishes nothing by itself.

The entries below are PlayroomNative's.

## v0.3.15-preview — 2026-12-16

- **16:10 works again.** In v0.3.14-preview every 16:10 game failed to convert: "The relinker stopped with code 2", "patch eboot.elf va=0x1f36b80 overlaps patch eboot.elf va=0x1f36b60" in the log (issue #28). The new `gatcha_count_cave` had been placed at `0x1f36b60`–`0x1f36b84`, over the first bytes of `camera_fov_cave` (`0x1f36b80`) in `PPSA01325-aspect-16x10.toml`. It now sits at `0x1f36bc0`. All 40 combinations the launcher can make (scene size, aspect ratio, game timing) were relinked.
- **The patch files are checked in every combination.** `Tools/check_patches.py` joins them as the launcher does and stops on overlapping entries, names used twice and caves outside the free space. The release build runs it before anything else, and `Tools/package_release.ps1` runs it too.
- **Hardware ray tracing stays on Auto when it is not touched.** On a PC with an AMD Radeon card the launcher draws the box unticked for Auto, and saving the settings (Play, closing the window, changing the language) then stored Off. On laptops with a Radeon integrated GPU and an NVIDIA RTX card, v0.3.12 did the same because it did not see the RTX card, so ray tracing stayed off after the update. A box that was not changed now keeps the stored value, `emulated` included. An Off that is already stored is kept, because it cannot be told from a player's own choice.
- The home page text for GTX cards said that ray tracing is computed in the game's shaders; since v0.3.13 it is off there.

## v0.3.14-preview — 2026-12-14

v0.3.13-preview was withdrawn after players reported a crash at start (below); its changes come with this version. That crash was not caused by v0.3.13: the same crash is in a player's log of 2026-12-07.

- **No crash at start when a game data file is missing.** Some games stopped right after reading the save with "memory access violation (0xC0000005)" (`rip` at guest `0x14b21bd`, `AstroPlayroom.exe+0x14c21bd`, read of `0xc0`). At start the game counts the 28 gatcha puzzle pieces (`gatcha_1` … `gatcha_28`, function `0x14b20d0`): it looks each one up in the puzzle table read from `data/prein/save_data/puzzles.xml` and reads its state without checking that it was found. Without that file the table is empty. Reproduced by running with a copy of the game data without `puzzles.xml`; a save without the pieces, or an all-zero save, does not crash. The patches `gatcha_count_call` and `gatcha_count_cave` in `Source/patches/PPSA01325.toml` count a missing piece as not collected; with them the same test starts and saves normally.
- **Play checks the game files the start needs.** Before starting, the launcher checks that `app0\data\prein\prein.xml`, `…\save_data\puzzles.xml` and `…\save_data\gatcha_prizes.xml` exist (`Game.MissingGameFiles`); a missing one means an incomplete dump or an `app0\data` link to a folder that no longer has it. Play names the missing files and asks before starting; `--play` (RecompLauncher) prints them. Only file presence is checked; the save is not read. A game read from `app0.zar` is not checked.

## v0.3.13-preview — 2026-12-13 (withdrawn)

- **Hardware ray tracing Off no longer runs the game's ray tracing in shaders.** Off (`nativeRt` = `0`, and Auto on AMD Radeon and GTX cards) used to run the game's BVH walks emulated in compute shaders: very large shaders (70-87k SPIR-V words) that ran in every frame. Players' graphics cards stopped in them (`vkQueueSubmit failed: ErrorDeviceLost`, "the GPU has not reached tick"): an RTX 4070 Laptop GPU in the intro, the Labo and Cooling Springs, and an RX 6600 at the title screen, where the unfinished GPU work held four emulated walks. NVIDIA driver 592.00 also crashed while compiling them (`nvoglv64.dll`). Off now also sets `KYTY_RT_EMULATION=0`: the walks run empty and their rays miss, so some reflections go missing. `nativeRt` = `emulated` keeps the old shader path.
- **Ray tracing on laptops with two graphics cards.** The launcher found the cards with `EnumDisplayDevices`, which lists only those that drive a display; on a laptop the NVIDIA GPU usually drives none. Next to a Radeon 890M an RTX 4070 Laptop GPU was not seen, so Auto turned ray tracing off as on an AMD-only PC. The launcher now also asks WMI (`Win32_VideoController`), which lists every present card; this also fixes the card name and the DLSS line on the home page of such laptops.
- **The game ends after a fatal engine error.** After a lost graphics device the game window closed but `AstroPlayroom.exe` stayed in Task Manager, and neither launcher saw the game end. The engine ended the process with `std::_Exit`, which runs every DLL's detach code, and the graphics driver's can wait forever after a lost device. It now uses `TerminateProcess` after writing the logs (patch `0021-terminate-on-fatal-error.patch`). The launchers explain exit codes 321 (engine error) and 322 (memory tracking error).

## v0.3.12-preview — 2026-12-08

- **Japanese, Chinese and Korean fonts.** A game set to one of these languages stopped at start-up: the game opens the console's CJK system font set, the package had no substitute for it (`sceFontOpenFontSet … file=(none)`), and the game then asserts on its text texture (`nativeTex.IsValid()`, `GfxSceneDynamicTexture.cpp`). The package now carries the Noto Sans CJK collections (`NotoSansCJK-{Light,Regular,Medium,Bold}.ttc`, about 76 MB, SIL OFL 1.1, notofonts/noto-cjk at a pinned commit, checked by SHA-256 in `Tools/get_fonts.ps1`), and the conversion copies `.ttc` files into `anyps5-fonts` beside the `.ttf` ones.
- **Hardware ray tracing is off by default on AMD Radeon cards.** On an RX 6600 the AMD driver failed to create a ray tracing compute pipeline (`vkCreateComputePipelines: ErrorUnknown`) and the game stopped at start; with ray tracing computed in the game's shaders it starts. The default setting (`nativeRt` = `1`, "Auto") now keeps native ray tracing on for NVIDIA RTX and Intel Arc and off for AMD Radeon; ticking the box on an AMD card stores `on` and turns it on there too. RecompLauncher: Hardware ray tracing → Auto / On / Off.
- **Memory: Automatic is the default.** It was Performance, which loads the game's memory up front: on a PC with 16 GB the game then held about 15.4 GB and Windows paged the rest to disk (a Ryzen 5 3600 / 16 GB player had about 200 slow frames every 10 s in GPU Jungle). Automatic loads it when first used on PCs with 20 GB or less (up to ~6 GB less RAM) and up front on bigger ones. Settings saved before keep their value: with 16 GB, choose Advanced → Memory → Automatic.

## v0.3.11-preview — 2026-12-07

- **Render scale for cards without DLSS** (Graphics → Render scale; RecompLauncher: Render scale). The game always draws its scene at 3840x2160 (it passes its UHD mode as a constant, 0x17665a9 and 0x17665de; its 1920x1080 HD branch is never used), so a GTX 1660 Super ran levels at 15-25 FPS, limited by the graphics card. With *Game Original*, the render scale applies the scene size patches of a DLSS mode (`PPSA01325-dlss-<mode>.toml`, the same game file as that DLSS mode) without DLSS: the game's own final pass stretches the smaller scene to the full image. Native (100%), Quality (67%, 2560x1440), Balanced (58%), Performance (50%, 1920x1080), Ultra Performance (33%, 1280x720). A 25% level (960x540) was tried and left out: the game's TAA jitter, one scene pixel per frame, made the whole picture shake at that size. Tested at 50% and 33% on an RTX 5080: full image, softer picture, stable.

## v0.3.10-preview — 2026-12-05

v0.3.9-preview was not released: its changes come with this version.

- **Game timing: Like PS5** (Graphics → Game timing; RecompLauncher: Game timing). On the PS5 the game moves exactly 1/60 s every frame. The `timestep_*` patches in `Source/patches/PPSA01325.toml` make each frame move by the time it really took (clamped to 1/120–1/30 s), so the game keeps its speed at any frame rate, but players reported physics that change with the frame rate: the frog suit pushed off or dropped by the leaf streams, rolling-ball jumps going too far, Astro falling through the floor or launched when the first dinosaur fight pulls the platform diagonally, and Astro walking through the raised floor and the left ramp in CPU Plaza. *Like PS5* relinks a variant without the `timestep_*` patches (`AstroPlayroom-…fixed60.exe`, made once, `DlssProfiles.WithoutPatches`) and holds the frame rate at 60 (the frame rate limit does not apply). Below 60 FPS the game slows down, as on the console. *Real time* stays the default.
- **Processors without AVX2 are named before the game starts.** The game runs the PS5's Zen 2 instructions directly (AVX2, FMA, BMI1, BMI2, LZCNT, MOVBE), so on an older processor (for example an Intel Xeon E3-1270 V2) the engine stopped at once with a line in the log only. The Play page says so, Play asks before starting and `--play` prints it (`HostCpu.TooOld`, from Windows' `IsProcessorFeaturePresent`). Needed: Intel 4th generation Core (Haswell) or newer, or AMD Ryzen.
- **Special bots (2024 update) now appear.** The four special bots (trophies 46-50) never showed up, even in a finished game. The game unlocks them only after it asks Sony's online service which month of the update has been released (0xa79ba0 reads `ArmadilloFeatureRegionLock` and `ArmadilloUnlockPhase` in the save, which only that lookup sets). The patch `vipbot_release_status` in `Source/patches/PPSA01325.toml` answers that all four months are released, as they were worldwide in 2024. The game also needs the PS5 artifact, given at the end of the story (0xa7a870); that check is unchanged. With it, entering PlayStation Labo announces the bots, opens the basement portal, and each bot waits in its level: Cooling Springs, GPU Jungle, SSD Speedway and Memory Meadow. Tested with a save holding the PS5 artifact: the bots unlock, the portal appears and the trophies unlock.
- **Steam Input notice.** Started from Steam (also as a non-Steam shortcut) with Steam Input on, a DualSense or DualShock 4 reaches the game as Steam's virtual controller, without motion sensor, touchpad or light bar (a player could not finish the motion parts of CPU Jungle). Steam lists the Sony controllers in `SDL_GAMECONTROLLER_IGNORE_DEVICES`; when it does, the Play page and `--play` say to turn Steam Input off for the game.

## v0.3.8-preview — 2026-12-03 (withdrawn)

Withdrawn on 2026-12-05 after a report of Astro sinking into the ground; `0020-graphics-guest-wave-size.patch` was removed and v0.3.7-preview is the current version again.

- **Clouds on AMD Radeon cards, second attempt** (`0020-graphics-guest-wave-size.patch`): the game mixes shaders written for 32-wide and 64-wide waves. The recompiler writes lane operations (ballots, first-lane reads, shuffles) for the guest's wave size and assumes the host subgroup has that size. Compute pipelines already required it; graphics pipelines did not, so on Radeon cards (64-wide by default) a wave32 pixel or vertex shader could run 64-wide and its lanes 32-63 read the wrong half. Graphics pipelines now require the guest's wave size for vertex and fragment stages when the driver allows it (`requiredSubgroupSizeStages`); mesh stages keep the driver's size. A `[subgroup]` log line names what the card supports and whether each mismatch was fixed or left. `KYTY_GRAPHICS_WAVE=0` turns it off. No change on NVIDIA (32-wide only), tested on an RTX 5080. Not verified on AMD yet.
- v0.3.7 logs from an RX 9060 XT ruled out the BC6H theory: no BC image (BC6H or BC5) gets storage usage on AMD, but the game never makes a storage view on one. Hardware ray tracing off did not change the clouds either.

## v0.3.7-preview — 2026-12-03

- **RecompLauncher: Graphics card and Record performance** in Advanced. RecompLauncher only shows the options in `recomplauncher.json`, and these two were missing; the card is a list (Automatic, NVIDIA GeForce, AMD Radeon RX, Intel Arc), since RecompLauncher has no text fields.
- **Clear shader cache** button in Advanced (asks first, shows the size, refuses while the game runs): it empties `_PipelineCache`, the same folder as RecompLauncher's Shader cache → Clear.
- **AMD cloud diagnostics** (`0019-block-storage-diagnostics.patch`): 0018 did not fix the clouds on an RX 9060 XT, so the engine now names the route. It logs `[block-storage]` lines (a limited number) for each block-compressed image created without storage usage, each storage view made on an image without storage usage (with the engine code that asked for it), and each write 0018 moves to a plain copy. `KYTY_NO_BC6H_STORAGE=1` treats BC6H as a format without storage, as Radeon drivers report it, so the AMD route can be followed on any card. A first run with it on an NVIDIA card: 48 BC6H images made without storage usage, no storage view on any of them, 0018 never used, and the clouds stayed right. So the BC6H warning is probably not what breaks the clouds; a log from an AMD card will confirm it.

## v0.3.6-preview — 2026-12-03

- **Clouds on AMD Radeon cards** (test, `0018-bc-storage-without-storage-usage.patch`): the game writes some block-compressed (BC6H) textures itself; AMD drivers refuse storage on BC formats, so the engine dropped those writes and the clouds rendered as flat, jagged shapes. Such a write now gets a plain image of its own and is copied into the compressed one on the GPU; `Image::CopyImage` counts the extent in source texels between compressed and plain images. NVIDIA is unchanged. Not verified on AMD yet.
- **DLSS map at native resolution immediately** and all DLSS modes marked as working (pull request #15 by miomjon).
- **Graphics cards without mesh shaders are named before the game starts**: the engine draws the PS5's primitive shaders as Vulkan mesh shaders and has no other way, so a GTX 10 series card (or older NVIDIA, AMD RX 400/500/Vega/5000, Intel UHD/Iris) closed the game at once ("Not implemented (!m_graphics.mesh_shader_enabled)"). The Play page says so, Play asks before starting, and `--play` prints it (`GraphicsCards.MeshShaders`, from the card's name). The README states the requirement: NVIDIA GTX 16 series or RTX, AMD RX 6000 or newer, Intel Arc.

## v0.3.5-preview — 2026-12-02

v0.3.4-preview was not released: its changes come with this version.

- **Invert camera** (Controls → Invert camera vertically / horizontally, right stick): like the PS5's system setting, which the game relies on instead of an option of its own. `0017-invert-camera.patch` flips only what the game reads (`ANYPS5_INVERT_CAMERA_X` / `_Y`); the Back + right stick tilt and the mouse camera are not affected.

- **German** in the launcher (Deutsch: all pages, tips, trophies, updates), also chosen automatically when Windows is in German.
- **Fewer antivirus false positives** (VirusTotal flagged the launcher with machine-learning heuristics, 12 engines on v0.3.3): the launcher has version information, a manifest (`asInvoker`) and an icon (`Tools/make_icon.ps1`); it has no network code (About → Updates opens the GitHub releases page; RecompLauncher users are updated by RecompLauncher) and downloads nothing (a development `nvngx_dlss.dll` is explained, with NVIDIA's page and the `runtime\dlss` folder opened); it starts the game without `cmd.exe` (`HostProcess.cs`, the log written by Windows) and makes the dump folder links itself instead of `cmd /c mklink /J`; it starts no PowerShell and no `reg.exe` as administrator (the DLSS indicator button explains how to turn it off); the trophy notice no longer scans the running processes or uses native window calls (a plain always-on-top window on the game's screen).
- **Aspect ratio** (Graphics → Aspect ratio: 16:9, 16:10, 21:9, 21:10): the game shows more of the world on ultrawide and 16:10 displays, and the HUD, menus and map stay a centered 16:9. The camera is patched per ratio (`Source/patches/PPSA01325-aspect-*.toml`; 16:10 keeps the horizontal view and shows more vertically through a small code cave in the projection builder) and AnyKyty patch `0016-playroom-aspect-hud.patch` centers the HUD, also with DLSS. The window is stretched to the display (set automatically); the first Play with a new ratio relinks and caches a matching executable. Details in [PATCHES.md](PATCHES.md#aspect-ratio).
- `Tools/check_dump.py` accepts the game's `eboot.bin` (a SELF with the `4f 15 3d 1d` magic, the one the launcher's unwrapper reads); it was refused, which stopped `install.ps1` at "Validation failed". `install.ps1` now shows four lines of the check's output.

## v0.3.3-preview — 2026-12-01

- **Updates install without PowerShell**: the launcher unpacks the package itself and the new launcher copies its package over the folder (`--install-update`, a small progress window), instead of a hidden PowerShell script run with `-ExecutionPolicy Bypass`, which some antivirus heuristics flagged. Saves, trophies, Output and the settings stay as before.

- **Updates no longer leave the game on an earlier engine**: RecompLauncher (and an update by hand) replaced the launcher but kept the converted game with the engine libraries it was converted with, so players on v0.3.2 still ran v0.2's engine (no trigger strength). The conversion now writes `Output\anykyty\PlayroomNative.runtime`; when the runtime differs, Play (launcher or `--play`, with a progress window) converts the game again first. Saves and trophies stay.
- **The "DLSS SDK - DO NOT DISTRIBUTE" text is gone**: it comes from NVIDIA's development `nvngx_dlss.dll` (RecompLauncher users had it), which always draws it. Play now finds that DLL (`DlssProfiles.ContainsWatermark`) and offers to download NVIDIA's release DLL from NVIDIA's own GitHub (`NVIDIA/DLSS`, `lib/Windows_x86_64/rel`), checks its NVIDIA signature and that it has no watermark, and keeps the development one as `nvngx_dlss.development.dll` (`DlssFix.cs`).
- **Memory mode** (Advanced → Memory): Performance maps the game's memory up front as before; Saving maps it when first used (up to ~6 GB less RAM, `KYTY_DIRECT_MEMORY_PAGES=demand`); Automatic saves on PCs with 16 GB or less. The default stays Performance until Saving has more testing.
- **Performance recordings for bug reports** (Advanced → "Record performance", `0015-frame-times-memory-log.patch`): every frame time (`frames.txt`, `KYTY_FRAME_TIMES`) and a memory line every 10 s (`[kyty-memory]`: private bytes, working set, video memory against its budget, host-visible memory). When the game closes the launcher writes `report.txt` (PC, settings, frame pacing, memory; no folder paths) and shows it. `PlayroomNative.exe --report <folder>` writes it again; `Tools/frame_stats.py` sums up recordings for development.

## v0.3.2-preview — 2026-12-01

- **Trigger strength "Off" from RecompLauncher works**: slider values stored with decimals (`0.0`) were not read, so the game used full strength. All sliders read decimals now.
- **Updates from the launcher** (`Updater.cs`): About → Updates and a sidebar button; downloads the release package, checks GitHub's SHA-256, installs it over the folder without touching Output (saves, trophies, converted game) or the settings, restarts and refreshes the game. Hidden with RecompLauncher, which updates the game itself.
- The log notes when the game turns the motion sensor on and off (`[pad] port N motion sensor on/off`), for an automatic tilt later.
- AnyKyty stays at `334040173f`: the 2026-12-01 upstream (`0f365fc`) measured slower in Astro's Playroom (73% of the time at 58-60 fps against 90%).

## v0.3.1-preview — 2026-12-01

- **Trophies**: a Trophies page in the launcher (icons, names, dates, progress) and a PS5-style trophy notice over the game in every launcher language (`Toast.cs`, `0013-trophy-notice.patch`); `_trophy` is kept by RecompLauncher updates; a record with CRLF line ends no longer stops the game.
- Tips and curiosities on the Play page.
- Xbox pads: Back + R3 tilt mode, fine haptics off by default and faint ones left out (`0014-tilt-toggle-haptics-gate.patch`).
- Xbox pads and keyboard/mouse are not fully smooth in motion sections yet; a motion-sensor controller is recommended.

## v0.3.0-preview — 2026-12-01

- **New launcher**: a full-window launcher with a sidebar (Play, Graphics, Controls, Advanced, About), in English,
  Italian, Russian, French and Spanish, in a window or full screen (F11), with your own game's art as the background
  (read at run time from your converted game or dump, never shipped), sliders for vibration and triggers, your
  graphics card's abilities on the Play page and the Xbox controller tips.

- **DualSense speaker audio** over USB and Bluetooth, with haptics over the same Bluetooth connection, by
  [miomjon](https://github.com/miomjon) (pull request #4, `0010-dualsense-speaker-hotplug.patch`).
- **Controller hot-plugging on Windows**, also by miomjon. Controllers can connect after startup, reconnect during
  play, and take over player 1 when connected or used (launcher: "The controller last connected or used is player 1").
- **Adaptive trigger strength** (`0011-trigger-strength.patch`, launcher "Trigger effects", `ANYPS5_TRIGGER_STRENGTH`):
  Off, Weak (33%), Medium (66%), Strong (100%), set with a slider from 0 to 100. The PS5 has the same setting ("Trigger Effect
  Intensity") and its default is **Medium**; PlayroomNative used to send every effect at full strength, so triggers
  pushed back much harder than on a console (reports: "vibrate like they are going to explode", and the gacha machine
  trigger "would not squeeze all the way" / R2 did not work there). The new default is Medium. Off turns the effects
  off and works out the trigger state from the trigger's travel, as for other controllers. Xbox trigger rumble follows
  the same percent. `ANYPS5_TRIGGER_LOG=1` prints each trigger effect and state for bug reports.
- **Gacha capsules break on R2 again** (silver and gold ones too): a feedback effect from position 0 reported
  "pushing" on an untouched trigger, so the game never saw a new hit; a vibration effect from position 0 reported
  "firing" the same way. Both now need the trigger moved (8 of 255), as KytyPS5 found for the same game
  (KytyPS5/KytyPS5#1132). Diagnosed with the new `ANYPS5_TRIGGER_LOG=1`, which also logs each L2 / R2 press depth.
- **NVIDIA GTX cards**: hardware ray tracing stays off (the driver would run it in software, far too slowly); ray
  tracing is computed in the game's shaders, as on cards without ray tracing.
- **Touchpad swipe on Xbox and other pads** (`0012-stick-touchpad-swipe.patch`, `ANYPS5_STICK_TOUCH`): hold Back and
  flick the left stick; the finger starts in the middle of the touchpad and follows the stick. Back alone is still the
  touchpad button.
- **Vibration sliders**: "Vibration" (every controller) and "Xbox pad haptics" (the DualSense's fine haptics on other
  pads' motors, default 20) are sliders in the launcher and in RecompLauncher.
- **Tilt angle** for Back + right stick and the mouse is now in the launcher (10-90 degrees, default 45).
- **Hardware ray tracing on/off** in Advanced (`KYTY_NATIVE_RT=0` computes ray tracing in shaders on any card).
- **Clearer notice for cards without DLSS**: the game runs normally on AMD, Intel and older NVIDIA cards with its own
  antialiasing; only DLSS needs an NVIDIA RTX card.

## v0.2.6-preview — 2026-11-30

- **Tilt that works without a DualSense** (`Source/anykyty-patches/0009-held-tilt-trigger-rumble.patch`). Xbox
  controllers (One, Series, 360) and most other pads have no motion sensor. Holding **Back** and pushing the right
  stick now sets the controller's angle and keeps it while the stick is held, with the accelerometer leaning too:
  before, only the turning speed was sent with gravity straight down, so the game saw the pad level again at once
  (report: the robot on the zip line did not lean). The mouse holds its tilt the same way. Tested with an Xbox One
  controller and the mouse.
- **Softer vibration on Xbox and other pads**: the DualSense's audio haptics, which the game plays almost all the
  time, rumbled their motors hard; off a DualSense they now reach the motors at 30% (`ANYPS5_HAPTICS_RUMBLE`). The
  game's own rumble keeps full strength, and Xbox triggers vibrate only for vibration effects.
- Also brings v0.2.5-preview (withdrawn before publishing, see below): NVIDIA DLSS by @miomjon, DLSS only on NVIDIA RTX,
  AMD FSR 2 and 3 coming soon, R2 weapons and the jetpack with any controller, microphone choice, and more.

## v0.2.5-preview — withdrawn (2026-11-30)

_Withdrawn before it was published: it was still building when the zip-line tilt and the Xbox vibration fixes were
ready, so it was replaced by v0.2.6-preview, which has everything below plus those fixes. Its tag was removed._

- **NVIDIA DLSS Super Resolution** on NVIDIA RTX cards, contributed by [miomjon](https://github.com/miomjon/PlayroomNative-DLSS):
  the game's own TAA pass is replaced by DLSS, fed with the game's motion vectors, depth and camera jitter; the HUD
  and the map stay at full resolution. Modes Quality, Balanced, Performance, Ultra Performance (scene sizes set by
  checked game patches, `Source/patches/PPSA01325-dlss-*.toml`). Patches `0005`–`0007`.
- **Fix that makes DLSS start at all** (`0008-cuda-before-guest-arena.patch`): NVIDIA's DLSS runs on CUDA, and
  `cuInit` failed with out of memory once AnyKyty had reserved every free address below 0xFC00000000 for the PS5
  memory map (`vkCreateDevice` with `VK_NVX_binary_import` returned `VK_ERROR_INITIALIZATION_FAILED`). CUDA now starts
  first, while the range below 512 GB (where the game maps memory at fixed addresses, from 0x300000000) is held.
  Tested on an RTX 5080: "Super Resolution evaluation succeeded", 60 fps.
- DLSS only where it can run: on graphics cards other than NVIDIA RTX the choice is greyed out and the game's own
  antialiasing is used (otherwise the lower DLSS scene size would show without the upscaler). The launcher says so in
  bold: "DLSS needs an NVIDIA RTX card. AMD FSR 2 and 3 are coming soon!"
- **AMD FSR 2 and 3 are coming soon**, for every graphics card (AMD, Intel and NVIDIA), from the same motion vectors
  and depth DLSS uses.
- RecompLauncher downloads `nvngx_dlss.dll` from NVIDIA's GitHub for RTX players (shared `nvidia.dlss` input, into
  `runtime\dlss`). It is never in the package.
- **NVIDIA Frame Generation is not offered yet**: it is in the code (miomjon's Streamline integration) but DLSS-G
  does not start in AnyKyty (`NGX create feature failed 0xbad0000b`) and switches DLSS off with it. Developers can
  try it with `PLAYROOM_FRAME_GENERATION_EXPERIMENTAL=1`.
- Also brings the v0.2.4-preview changes, built but not published on their own: R2 weapons (the minigun) fire with
  any controller, motion with Back + right stick or the mouse, touchpad swipes with the mouse captured, microphone
  choice, and the v0.2.3 ones ("Compiling shaders" notice can be hidden, Big Picture full screen).
- AnyKyty updated to `334040173f` (2026-11-30, 29 commits after `2b1505e408`); patch application through a
  temporary git index (`Tools/anykyty_patches.ps1`).

## v0.2.4-preview — 2026-11-30

- **Fix: R2 weapons with controllers other than the DualSense** (report: the minigun aimed but never fired, with two
  different pads). The game asks for the DualSense's adaptive-trigger state ("fired" once the trigger passes the
  weapon's break point); only a real DualSense reported it, every other pad and the keyboard always said "off". It is
  now worked out from the trigger's travel and the effect the game set
  (`Source/anykyty-patches/0004-trigger-state-without-dualsense.patch`). A DualSense still reports its own.
- **Motion with any controller**: on controllers without motion sensors (Xbox and others), hold **Back** (View) and
  move the right stick to tilt, as in other PC ports (`Source/anykyty-patches/0002-stick-gyro.patch`,
  `ANYPS5_STICK_GYRO=1`, on by default). Back alone still presses the touchpad; DualSense, DualShock 4 and Switch Pro
  keep their own sensor.
- **Motion with the mouse**: new option (off by default) that makes the captured mouse also tilt the controller, with
  AnyKyty's own `ANYPS5_MOUSE_GYRO`, and a **Strength** setting (default 0.5, tester: full scale was too sensitive;
  `ANYPS5_MOUSE_GYRO_SCALE`, `Source/anykyty-patches/0003-mouse-gyro-scale-touch-key.patch`).
- **Touchpad swipes with the mouse captured**: hold the **Touchpad key** (Left Alt by default; Left Ctrl, Caps Lock or a
  mouse side button in the launcher) and move the mouse; the camera stays still meanwhile (`ANYPS5_MOUSE_TOUCH_KEY`,
  same patch). The free-cursor left-button drag works as before.
- **Microphone choice** in the launcher: the Windows default, or any microphone plugged into the PC (headset, webcam,
  DualSense on USB), passed as `ANYPS5_AUDIO_IN_DEVICE`. One that is missing when the game starts falls back to the
  Windows default.
- RecompLauncher: settings for motion with any controller and with the mouse, its strength, and the touchpad key.
- Also brings the v0.2.3-preview changes, which were built but not published on their own: the "Compiling shaders"
  notice can be hidden, Big Picture mode starts full screen, and the README explains how your copy is checked.

## v0.2.3-preview — 2026-11-30

- **The "Compiling shaders" box can be hidden**: new setting **Show the "Compiling shaders" notice in game** in the
  launcher (Advanced) and in RecompLauncher (`compileNotice`, environment `ANYPS5_COMPILE_NOTICE=0`). It hides only
  the small in-game box shown while new shaders compile; the short stutter it explains stays, and the full-screen
  progress at startup always shows. This is the first change to AnyKyty itself:
  `Source/anykyty-patches/0001-compile-notice-switch.patch`, applied by `Tools/build_anykyty.ps1` and carried in the
  package's `licenses/anykyty-patches/`.
- **RecompLauncher Big Picture mode starts the game full screen** (`RECOMPLAUNCHER_MODE=bigpicture`) when the window
  setting is "Windowed", so a controller player never needs F11. Desktop mode and the other window settings are
  unchanged.
- README: RecompLauncher and verified-developer badges (light and dark, as RecompLauncher's guide gives them); the
  game is listed in RecompLauncher.
- README: "Checking your copy" explains what RecompLauncher, PlayroomNative.exe and the conversion check, and why
  RecompLauncher's verified-copy badge (`dumps`, a Redump CRC32 of one disc image) does not apply to a PS5 dump folder.

## v0.2.2-preview — 2026-11-30

- **Dumps packed as .zar** (ZArchive), which take about 13 GB instead of more than 30 GB
  ([request](https://github.com/KakaoXI/PlayroomNative/issues)). `PlayroomNative.exe` accepts a single `.zar` of the
  dump folder (button **.zar...**, or `--prepare --game <file.zar>`), or a dump folder with `eboot.bin`, `sce_module`
  and `sce_sys` loose and the rest packed in a `.zar` beside them (also usable from RecompLauncher). The conversion
  copies eboot.bin, sce_module and sce_sys out of the archive with the new `runtime\zarextract.exe` (built on
  AnyKyty's own ZArchive and zstd libraries) and places the archive beside the game as `app0.zar`, which AnyKyty reads
  directly: a hard link when it is on the same drive, else a symbolic link (Windows developer mode), else a copy.
  An archive that keeps the game inside a subfolder is refused with an explanation.
  Tested: conversion from a `.zar`, from a mixed folder and from a plain folder, switching between them, with
  `AstroPlayroom.exe` byte-identical each time. Not yet played through with a full `.zar` of the game.
- **Fix: Convert in the launcher window** could fail at once with "Invoke or BeginInvoke cannot be called on a control
  until the window handle has been created" ([#1](https://github.com/KakaoXI/PlayroomNative/issues/1)). The
  conversion now starts once its window is shown. `--prepare` was not affected.

## v0.2.1-preview — 2026-11-29

- **Release packages built by GitHub Actions** (`.github/workflows/release.yml`): every tag builds AnyKyty and
  `PlayroomNative-<tag>-Windows-x64.zip` on a GitHub runner and attaches it to the tag's release, created as a draft
  until the package is tested. RecompLauncher then installs and updates from the published releases.
- **No build-machine folder names in the binaries**: `Tools/build_anykyty.ps1` compiles AnyKyty, including its
  separate Kyty core build, with `-ffile-prefix-map`, and `Tools/package_release.ps1` refuses a package that still
  contains the build folder, the user profile or the user name. (The v0.2.0 package, never published, had the build
  folder in 13 libraries.)
- Fonts are downloaded by the shared `Tools/get_fonts.ps1` (pinned commit, SHA-256 checked) for `install.ps1` and
  the package.
- Package checked for hidden dependencies: every DLL its 420 binaries import is in the package or part of Windows.

## v0.2.0-preview — 2026-11-29

- **Windows release package** `PlayroomNative-v0.2.0-preview-Windows-x64.zip` (about 180 MB, no game files):
  `PlayroomNative.exe` and a prebuilt runtime (AnyKyty `2b1505e408` built unmodified, MinGW runtime, game patches,
  keyboard/mouse profile, Noto Sans fonts) with license texts and `SOURCE.txt`. Unzip, choose your dump, Convert, Play:
  no Python, compiler or download needed. Made by `Tools/package_release.ps1`.
- **Conversion without Python**: `PlayroomNative.exe --prepare --game <dump>` and the Convert button use C# ports of
  AnyKyty's `unwrap_self.py` and of `prepare_eboot.py` (`Source/launcher/SelfUnwrap.cs`, `Prepare.cs`).
  `Tools/check_unwrap_port.ps1`: eboot.bin and both bundled modules come out byte-identical to the Python tools.
  Tested from the extracted package in a clean folder: conversion in 9 seconds, `AstroPlayroom.exe` byte-identical to
  the source build, same 418 libraries and app0 layout; the dump unchanged (same file count before and after).
- **RecompLauncher manifest** `recomplauncher.json` in the package (inputs, prepare, start, settings, saves, logs,
  exit codes), valid against RecompLauncher's schema. Not yet submitted to RecompLauncher.
- Not yet checked by a tester: starting the game from the package.

## v0.1.4-preview — 2026-11-29

- **Settings launcher `PlayroomNative.exe`** (`Source/launcher/PlayroomNative.cs`, built by `Tools/build_launcher.ps1`
  with the C# compiler that ships with Windows, so nothing has to be installed). A window with the dump folder and
  Convert / Update, resolution, window mode, frame-rate limit, VSync, upscaling, HDR, mouse speed, touchpad swipe,
  vibration, game language, overlay, shader-compiling mode, GPU and frame-time recording, plus Play, Saves and Logs.
  Settings in `PlayroomNative.settings.json`. Command line: `--play`, `--prepare --game <dump>` (progress lines,
  for RecompLauncher later), `--print-env`.
- `install.ps1` builds the launcher and points the desktop shortcut to it.
- Checked: settings file round trip, the environment for every option, invalid values ignored, a broken settings file
  reported, the window at 100 % scale. Not yet checked by a tester: starting the game from the launcher.

## v0.1.3-preview — 2026-11-29

- **AnyKyty updated** from `978fc506c8` (2026-11-28) to `2b1505e408` (2026-11-29): 57 upstream commits, among them
  fixes for GPU memory hooks and buffer budgets and performance work on the GPU command thread and shader tables.
  Tester run on the update (CPU Plaza and five worlds, about 3 minutes): no crash; median 60 fps, 86 % of
  30-frame windows at 55 fps or more; world loads 1–3 s as before.
- **Mouse camera**: sensitivity 2 → 4, linear response (`MouseCurve` 1), higher minimum tilt
  (`MouseDeadzoneOffset` 0.3) so slow movements always turn the camera, `MouseMaxSpeed` 1.5.
- **Touchpad swipe with the mouse**: the launchers set `ANYPS5_MOUSE_TOUCHPAD=1`; with the cursor free, holding the
  left mouse button and dragging swipes the touchpad.

## v0.1.2-preview — 2026-11-29

- **One-step installer**: `install.ps1` (or double-click `install.bat`) checks Git, Python, CMake and Ninja (offers to
  install only what is missing), finds and checks your dump, builds AnyKyty, downloads the Noto Sans font substitutes
  (pinned commit, SHA-256 checked), backs up the saves, converts the game and creates a desktop shortcut.
- `Tools/build_anykyty.ps1 -DownloadToolchain` no longer downloads a toolchain that is already extracted.
- README: roadmap (stability and native performance first, then a graphical launcher, then FSR / frame generation and
  DLSS / Reflex as licenses allow); stale mentions of the withdrawn read patch removed.
- AnyKyty is still unmodified; game patches unchanged.

## Withdrawn read patch — 2026-11-29

- An earlier `v0.1.2-preview` added an AnyKyty patch for world loading (one host handle per file, positional reads
  of up to 1 MiB; reads for entering GPU Jungle 108,288 → 24,235, busy disk time 10 s → 8 s). It crashed at start
  (heap corruption) and was withdrawn; its release was removed and the version number reused above. AnyKyty is
  unmodified again.

## v0.1.1-preview — 2026-11-29

- **PC-style keyboard and mouse controls**: `Source/input/anyps5-input.PPSA01325.ini` is copied beside the
  executable (WASD to move, mouse camera after pressing the middle mouse button or F7, Space to jump, left mouse
  to punch; table in BUILD.md). Checked that the game starts with the profile; the in-game button meanings still
  need a tester's confirmation.
- **Benchmark without a controller**: `Tools/bench_anykyty.ps1` boots the game with a scripted pad, picks CONTINUE,
  pans the camera in CPU Plaza and reports fps, slow chunks, long frames and every world load time
  (`Tools/bench_report.py`). Baseline measurements are still to be made.
- Tester report (keyboard and mouse): mostly 55–60 fps with occasional microstutter.

## v0.1.0-preview — 2026-11-28 — AnyKyty

- **Runtime is now [AnyKyty](https://github.com/simnJS/AnyPS5/tree/AnyKyty)** (commit `978fc506c8`): the AnyPS5
  relinker and system libraries with the Kyty graphics core in pipelined threads. Built on Windows with
  WinLibs GCC 15.2.0 r7 and LLVM 23.1.6 (`Tools/build_anykyty.ps1`).
- New `Tools/build_anykyty_game.ps1`: unwraps and prepares the dump's executables, relinks with the game patches and
  assembles `Output\anykyty`. New launchers `Tools/play_anykyty.bat` and `Tools/play_anykyty_measure.bat`.
- New game patch `silence_asserts` (assert reporter returns 0), replacing per-site workarounds for the physics
  NaN asserts.
- Preliminary results: CPU Plaza about 45–60 fps, GPU Jungle 60 fps in several sections with some drops,
  DualSense haptics working, no black flashes or audio distortion observed; freezes of a few seconds when worlds load.
- Removed the earlier runtimes and their scripts, configuration and source patches (AnyPS5's own Vulkan driver path and
  the Kestrel emulator), and the development logs that described them.

## 2026-11-28 — earlier work (summary)

- Dump extracted from the owner's debug package with Packwright (built from source).
- First runtime: AnyPS5 relinker with its own AGC → Vulkan driver. The game booted and was playable in CPU Plaza
  but ran at about 10 fps (CPU-bound graphics translation).
- Game patches written: real-time timestep (ported from Kestrel's patch data), physics assert continue.
- Evaluation runtime: the Kestrel emulator (KytyPS5 fork) reached 30–50 fps; Cooling Springs was completed there,
  but its single graphics thread, missing DualSense features and black flashes led to the move to AnyKyty.
