# Game patches — Astro's Playroom (PPSA01325) 01.905.000

`Source/patches/PPSA01325.toml` is applied by the AnyKyty relinker (`relinker --patches`) when the game is converted:
by `Tools/build_anykyty_game.ps1` from source, or by `AstroTurbo.exe` (Convert / `--prepare`) from the release
package, which carries the same file in `runtime\patches\`. Each entry names an address (guest VA in `eboot.elf`), the
expected original bytes and the new bytes. The relinker checks the original bytes first; a mismatch stops the
conversion, so the patches only apply to version `01.905.000`. They contain no game code beyond the bytes they
replace, and the dump itself is never modified.

| Name | Address | Change | Purpose | Status |
|---|---|---|---|---|
| `timestep_call` | `0x1842e83` | `e8 28 00 00 00` → `e8 78 3c 6f 00` | `Application::Run` calls the timestep code cave instead of the one-frame function | tested |
| `timestep_cave` | `0x1f36b00` | zero tail → 96-byte cave | `dt = clamp(now − last, 1/120 s, 1/30 s)` from `sceKernelGetProcessTime` | tested |
| `timestep_getter` | `0x1b4b930` | `c5 fb 10 05 …` → `c5 fa 5a 05 …` | the 1/fps getter returns `(double)dt` | tested |
| `nan_assert_continue` | `0x19097f0` | `cd 41` → `66 90` | continue after the `!pos.IsNan()` assert's debugger break at this one site | tested; superseded by `silence_asserts` |
| `silence_asserts` | `0x1b3dd20` | `55 48 89 e5` → `31 c0 c3 90` | the assert reporter returns 0: no assert output and no debugger break at any of the 11,056 assert sites | tested |
| `vipbot_release_status` | `0xa79ba0` | `55 48 89 e5` → `b0 01 c3 90` | the special bots' release check (2024 update) always answers "released"; offline only Sony's online lookup could set it. The bots still need the PS5 artifact | tested 2026-12-05 (bots, portal, trophies) |
| `gatcha_count_call` | `0x14b21bd` | `48 8b 83 c0 …` → `e9 fe 49 a8 00`, `cc` x 9 | the start-up count of the gatcha puzzle pieces jumps to the cave instead of reading a piece's state unchecked | tested 2026-12-14 without `puzzles.xml` (cave then at `0x1f36b60`); at `0x1f36bc0` a normal start at 16:10 with DLSS Balanced and Like PS5 2026-12-16 |
| `gatcha_count_cave` | `0x1f36bc0` | zero tail → 36-byte cave | a piece missing from the puzzle table, or without its state, counts as not collected | as above |

"Tested" means used in the preliminary play sessions of 2026-11-28 (CPU Plaza, GPU Jungle, a Cooling Springs save);
it is not a full-game verification.

## Timestep (game speed)

The game advances a fixed 1/60 s per frame, so it runs in slow motion below 60 fps. The three `timestep_*` entries
make it advance by the real elapsed time. They are ported from the patch "Astro's Playroom - correct speed at any frame
rate" by yugendren ([Kestrel](https://github.com/Yugendren/Kestrel/blob/a46319947550d9351f992ab237f0254596753056/patches/PPSA01325.xml),
GPL-2.0); the upper bound of a step was lowered from 1/10 s to 1/30 s. Below 30 fps the game slows down slightly
instead of taking very large physics steps.

Some physics depends on the step size, not only on the elapsed time: players reported the frog suit dropped by the leaf
streams, rolling-ball jumps going too far, falls through the floor in the first dinosaur fight and through the raised
floor of CPU Plaza, changing with the frame rate. The launcher's **Game timing → Like PS5** relinks a variant without
the three `timestep_*` entries (`AstroPlayroom-…fixed60.exe`) and holds the frame rate at 60, so every step is 1/60 s
as on the console. **120 FPS** keeps the normal program and sets the step to exactly 1/60 s from outside (engine patch
`0028`), with a predicted picture after each step.

`timestep_cave` lives in the zero tail of the text segment (`0x1f36b00`–`0x1f38000`), which
`Tools/prepare_eboot.py` (or its C# port in the launcher) makes file-backed in the build copy of `eboot.elf` before
relinking. All code caves share that tail: `timestep_cave` `0x1f36b00`–`0x1f36b5b`, `camera_fov_cave` `0x1f36b80`–`0x1f36bb0`
(16:10 file), `gatcha_count_cave` `0x1f36bc0`–`0x1f36be4`. The launcher joins the base file with a DLSS file and an aspect
file, so a new cave must be free in all of them: `Tools/check_patches.py` checks every combination, and the release
build runs it.

## Physics asserts

In Cooling Springs some physics bodies report NaN positions and rotations every frame
(`PhysicsRigidBody.cpp:95/102/109/120`, about 1,700 asserts per second). The game's assert macro reports through
`0x1b3dd20` and, when the reporter returns non-zero, executes `int 0x41` (a debugger break) and then continues by
itself. On the PC runtime that break is fatal. `silence_asserts` makes the reporter return 0 immediately, so every
assert site continues as the game's own code intends, without the cost of formatting and logging each report.
The NaN itself comes from an entity position getter (virtual call `[rax+0x70]` in `0x10d9c50`); its root cause is
still unknown.

`Tools/find_asserts.py <eboot.elf>` lists the assert sites with their source file and line.

## Aspect ratio

The launcher's **Aspect ratio** (16:9, 16:10, 21:9, 21:10) relinks the game with one more patch file,
`Source/patches/PPSA01325-aspect-<ratio>.toml`, on top of `PPSA01325.toml` (and the DLSS mode file, when DLSS is on).
The variant executable is cached as `AstroPlayroom-aspect-<ratio>.exe` (`AstroPlayroom-dlss-<mode>-aspect-<ratio>.exe`
with DLSS), built by `DlssProfiles.Executable`. At 16:9 nothing changes.

| Name | Address | Change | Purpose | Status |
|---|---|---|---|---|
| `camera_aspect_ctor` | `0x161970d` | `398ee33f` (16/9) → the new aspect as a float | the camera constructor's default aspect (field `+0x1ac`) | 21:9 tested |
| `camera_aspect_clone` | `0x16198c8` | same | the camera clone constructor's default aspect | 21:9 tested |
| `camera_fov_jump` | `0x1619bcf` | `c4e3794ac310` → `e9 accf9100 90` | 16:10 only: the projection builder jumps to the cave in place of the `vblendvps` that selects P11 | start-up only |
| `camera_fov_cave` | `0x1f36b80` | zero tail → 48-byte cave | 16:10 only: the displaced `vblendvps`, then `P11 *= 0.9` (4 x `0.9f` at `+0x20`), then the jump back to `0x1619bd5` | start-up only |

The camera's vertical FOV is fixed and its projection is `P11 = cot(fov/2)`, `P00 = P11 / aspect`. A larger aspect
therefore widens the view at the same vertical FOV (21:9 and 21:10). 16:10 is narrower than 16:9, so the aspect alone
would crop the sides: the cave multiplies P11 by `1.6 / (16/9) = 0.9`, which keeps `P00` (the horizontal view) as at
16:9 and shows more above and below instead. The cave follows `timestep_cave` in the zero tail of the text segment.

The render target stays 16:9 (3840 x 2160, or 1920 x 1080 and the DLSS sizes), and the window is stretched to the
display (`KYTY_STRETCH=1`, set by the launcher): the 3D picture, drawn with the new aspect in the 16:9 picture, comes
out undistorted. The HUD would be stretched with it, so AnyKyty patch `0016` (`PLAYROOM_HUD_ASPECT`, also set by the
launcher) composes the final picture from a HUD image whose content sits in the central part that the stretch turns
back into a 16:9 region (`1/aspect * 16/9` of the width for wide ratios, `aspect / (16/9)` of the height at 16:10); the
rest of that image is the HUD's own edge column (row), so an empty HUD stays empty. The projection patches were found
by tracing the camera class (`0x16196c0` constructor, `0x1619850` clone constructor, `0x1619a90` projection builder).

Not covered: shadow and culling bounds were not traced (they follow the projection; check pop-in at the screen edges),
full-screen 2D screens such as the title screen stay a centered 16:9 picture, and the orthographic UI cameras are
unchanged. 16:10 was checked to start and run; its picture is untested.

## Engine patches (AnyKyty)

| | |
|---|---|
| Repository | <https://github.com/simnJS/AnyPS5> |
| Branch | `AnyKyty` |
| Commit used | [`334040173f`](https://github.com/simnJS/AnyPS5/commit/334040173fef0325fb709057b67420898caf360d) |
| License | GPL-2.0 |
| What it combines | the [AnyPS5](https://github.com/boykopovar/AnyPS5) relinker and system libraries, and the Kyty graphics core ([KytyPS5](https://github.com/KytyPS5/KytyPS5)) in pipelined threads |

The AnyKyty source is used with the project patches in `Source/anykyty-patches/`, which
`Tools/build_anykyty.ps1` applies in order and the release package carries in `licenses/anykyty-patches/`:

| Patch | Change |
|---|---|
| `0001-compile-notice-switch.patch` | `ANYPS5_COMPILE_NOTICE=0` hides the small in-game "Compiling shaders" box (launcher: **Show the "Compiling shaders" notice in game**). The full-screen progress at startup stays. |
| `0002-stick-gyro.patch` | `ANYPS5_STICK_GYRO=1`: on a controller without motion sensors, Back held with the right stick moved turns the motion sensor (`ANYPS5_STICK_GYRO_SPEED` rad/s at full tilt, default 3) instead of the camera. Back alone still presses the touchpad. |
| `0003-mouse-gyro-scale-touch-key.patch` | `ANYPS5_MOUSE_GYRO_SCALE` scales the mouse tilt (launcher: **Strength**, default 0.5). `ANYPS5_MOUSE_TOUCH_KEY` (a key such as `Left Alt`, or `Mouse X1` / `Mouse X2`) held with the mouse captured puts a finger on the touchpad and moves it with the mouse instead of the camera (`ANYPS5_MOUSE_TOUCH_SPEED` touchpad units per count, default 2). |
| `0004-trigger-state-without-dualsense.patch` | Without a DualSense trigger report (DualShock 4, Xbox and other pads, keyboard), the adaptive-trigger state the game asks for (`scePadGetTriggerEffectState`) is worked out from the trigger's travel and the effect the game set, instead of always "off". Fixes the minigun on R2 that aimed but never fired. |
| `0005-playroom-dlss.patch` | DLSS Super Resolution and a native-resolution HUD, including the Options map (by miomjon). |
| `0006-playroom-frame-generation.patch` | Optional Streamline Frame Generation with hardware-checked multipliers (by miomjon; not offered yet, see above). |
| `0007-windows-resource-compiler.patch` | MinGW resource compilation works in Windows paths with spaces (by miomjon). |
| `0008-cuda-before-guest-arena.patch` | With DLSS or Frame Generation chosen, CUDA (which NVIDIA's DLSS runs on) starts before AnyKyty reserves the guest address space, while the range below 512 GB, where the game maps memory at fixed addresses, is held. Without it `cuInit` fails with out of memory and DLSS never starts. |
| `0009-held-tilt-trigger-rumble.patch` | Tilt that holds: on pads without a motion sensor, Back + right stick sets the angle (up to `ANYPS5_TILT_MAX_DEGREES`, default 45) and the accelerometer leans with it, so the game sees the controller tilted (zip lines); the mouse holds its tilt the same way. Off a DualSense, audio haptics reach the motors at `ANYPS5_HAPTICS_RUMBLE` percent (default 30), and only vibration effects rumble Xbox triggers, not resistance. |
| `0010-dualsense-speaker-hotplug.patch` | DualSense speaker audio over USB and Bluetooth, Windows controller reconnection, and automatic player-1 assignment (by miomjon, pull request #4). |
| `0011-trigger-strength.patch` | `ANYPS5_TRIGGER_STRENGTH` (0-100 percent) scales the adaptive trigger effects the game sets, like the PS5's Trigger Effect Intensity; 0 sends them as off and the trigger state then comes from the trigger travel. `ANYPS5_TRIGGER_LOG=1` logs each effect and trigger state. |
| `0012-stick-touchpad-swipe.patch` | `ANYPS5_STICK_TOUCH=1`: on a controller without a touchpad, Back held with the left stick moves a finger from the middle of the touchpad towards its edge (a swipe); the left stick does not move Astro meanwhile. |
| `0016-playroom-aspect-hud.patch` | `PLAYROOM_HUD_ASPECT=<camera aspect>` (set by the launcher's **Aspect ratio**): the final picture is composed with the HUD image blitted into its central 16:9 part, the rest filled from the HUD's own edge column or row, so the window's stretch turns it back into an undistorted centered 16:9 HUD; works on the stock path and on DLSS's replayed HUD. |
| `0022-faster-graphics-core.patch` | The graphics core: fewer checks and copies per draw, draws prepared ahead, instant thread wake-ups, own processor cores for the two busiest threads, faster shaders, all shaders prepared before the start. See [docs/PERFORMANCE.md](docs/PERFORMANCE.md). |
| `0023-faster-system-libraries.patch` | The PS5 system libraries: cheaper waiting, locks, memory, file and audio calls; faster texture copies. |
| `0024-playroom-game-code.patch` | Replacements for a few heavy pieces of the game's own code (physics pair search, collision loop, draw lists, per-frame memory). Each one looks for its place in the program, checks it, and stays off if it does not match. |
| `0025-prepare-shaders-first.patch` | The progress shown before the first start counts every shader job and stays until the last one is done. `ANYPS5_PREPARE_ONLY=1` (the launcher's **Prepare shaders**) prepares them and closes without starting the game. |
| `0026-clean-exit.patch` | When the game is closed, a game thread that still needs the stopped graphics core waits for the end of the process instead of ending it with a fatal error (code 321). |
| `0027-prepare-waits-for-caches.patch` | Prepare shaders waits until the shader caches are written before it closes. |
| `0028-120-fps-extra-pictures.patch` | `ANYPS5_EXTRA_PICTURES=1` with `ANYPS5_VBLANK_HZ=120` (the launcher's **120 FPS**): steps of exactly 1/60 s and a predicted, fully drawn picture after each one, started just in time for the screen. For all rates: the picture the graphics thread has prepared for the window is used instead of being copied a second time, large textures are copied to the card in one piece before they are unpacked, and `ANYPS5_WINDOW_ASIDE=1` keeps the window of a test run off the screen without taking the focus. |
| `0029-idle-fix-flicker-log-audio-devices.patch` | 120 FPS: the predicted poses of every object have their own buffer (several threads wrote one shared buffer), and attached objects follow what they hang on. Sound: `ANYPS5_AUDIO_DEVICE` also works for the game's main sound and falls back to the Windows default while the device is missing, `ANYPS5_PAD_SPEAKER_VOLUME=0..200` sets the controller's speaker in percent. Microphone: the DualSense's own is no longer muted over USB (`ANYPS5_PAD_MIC=0` mutes it), `ANYPS5_AUDIO_IN_DEVICE=dualsense` chooses it. Log (`KYTY_SLOW_LOG`): flickers with pictures, marks with L3 + R3, sound gaps, freezes, memory (`KYTY_SLOW_LOG_FILM=0` and `KYTY_SLOW_LOG_PICTURES=0` switch the picture parts off). |
| `0030-predicted-poses-from-animations-movement-log.patch` | 120 FPS: Astro's predicted pose comes from the game's own animation clips (`AnimationClips.hpp`, reads PlayStation Edge animations from the player's files) and from his last half minute, mixed for each bone by which of the two was right just before; what he wears follows the bone it sits on. Every bone of every object goes ahead only as far as its last two steps agree. With `KYTY_SLOW_LOG=<file>` each predicted picture is compared bone by bone with the real path, and Astro's movements are written to `<file>_moves_<time>.bin` (`MoveLog.hpp`; `ANYPS5_LOG_MOVES=0` off, `ANYPS5_FLICKER_STRICT=0` the old, coarser check). |
| `0031-radeon-shader-hangs.patch` | AMD Radeon: the card stopped responding (code 321) when the first level loaded. Pixel shaders in which helper pixels take part in masks and lane reads now leave that to the driver (`VK_KHR_shader_quad_control`, `VK_KHR_shader_maximal_reconvergence`) instead of masks rebuilt in the shader. By itself only on AMD, where the driver has both; `KYTY_NATIVE_QUADS=0` nowhere, `1` on every card that has both. |

The 120 FPS mode (`0028`) can be switched off in parts, for finding the reason of a fault: `ANYPS5_EXTRA_PICTURES=0` all of it,
`ANYPS5_EXTRA_INPUT=0` the newest input, `ANYPS5_EXTRA_LIMBS=0` Astro's animation,
`ANYPS5_EXTRA_CLIPS=0` the game's animation files, `ANYPS5_EXTRA_BRAKE=0` and `ANYPS5_EXTRA_BONES=0` the limit for each bone of Astro and of all others, `ANYPS5_EXTRA_SHOT=0` waiting for parts that shoot into the picture, `ANYPS5_EXTRA_CARRY=0` what he stands on or
holds, `ANYPS5_EXTRA_OTHERS=0` all other objects, `ANYPS5_EXTRA_STOP=0` the check for floors and walls, `ANYPS5_EXTRA_LATE=0`
starting the extra picture later, `ANYPS5_EXTRA_FIT=0` fewer pictures on slower PCs, `ANYPS5_EXTRA_DROP=0` leaving out late ones,
`ANYPS5_STEP_PACE=0` starting steps just in time, `ANYPS5_STEP_SKIP=0` steps without a picture below 60 FPS, `ANYPS5_EXTRA_CHECK=0` the check that the game is unchanged after each
extra picture.

The build also maps source paths to relative ones (`-ffile-prefix-map`) so the binaries carry no build-machine folder
names.
