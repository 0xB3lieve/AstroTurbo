# Testing on another PC

About 20 minutes. Most useful right now: **AMD Radeon**, **Intel Arc**, **Intel processors** and processors with
**6 cores**, because little or nothing of the new code has run on them yet.

## 1. The test

1. Unzip the package, start `AstroTurbo.exe`, choose your dump, press **Convert**.
2. **Graphics**: Frame rate limit **120 FPS**, Upscale type **Game Original (TAA)**, resolution of your display.
3. **Advanced**: tick **Record performance**.
4. Press **Play**. The first start prepares all shaders: please note how long it takes.
5. In **CPU Plaza** and in **GPU Jungle**: stand still for 20 seconds at the start, then play for two minutes. Take one
   screenshot in each, with the overlay on (F10).
6. Quit from the game's menu. A folder opens with `report.txt` and `frames.txt`.

## 2. The same with the original

[PlayroomNative v0.3.15-preview](https://github.com/KakaoXI/PlayroomNative/releases) in another folder, same settings,
same places. It has no 120 FPS option; start it from a command prompt in its folder like this:

```
set ANYPS5_VBLANK_HZ=120
PlayroomNative.exe
```

## 3. What to send

- `report.txt`, `frames.txt` and the screenshots of both versions. `report.txt` holds no personal data.
- `run.log` from the same folder if something went wrong. It can contain folder names, and so your Windows user name.
- Anything that looks wrong only in this version: flicker, missing objects, black or odd colours, stutter, a crash.
- In 120 FPS: anything that shakes, jumps back and forth or leaves a trail while it moves, above all on moving platforms,
  in suits and in boss fights. `run.log` has lines with `extra pictures:` that help to find the reason.

## If it crashes, does not start or is slower than the original

Try these one at a time and say which one helps. Each is typed in a command prompt in the folder, followed by
`AstroTurbo.exe`:

| Try | It switches off |
|---|---|
| launcher, Advanced: Hardware ray tracing off | the graphics card's ray tracing |
| rename `Output\anykyty\assets\pipelines` | preparing all shaders before the start |
| `set KYTY_EXECUTE_OWN_CORE=0` | both reserved processor cores (6 cores, older Ryzen) |
| `set KYTY_GAME_OWN_CORE=0` | only the core of the game's main thread |
| `set ANYPS5_AMD_INSTRUCTIONS=0` | the PS5's own instructions on AMD processors |
| `set ANYPS5_PAIR_SEARCH=0` | the new physics pair search |
| Graphics: Frame rate limit **60 FPS** | the extra pictures of the 120 FPS mode |
