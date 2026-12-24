# Third-party notices

The build scripts download third-party dependencies from their official sources. Adapted code in the launcher
and runtime patches is credited below.

The Windows release package (`AstroTurbo-<version>-Windows-x64.zip`, made by `Tools/package_release.ps1`)
redistributes binaries: AnyKyty built from the commit named in its `SOURCE.txt` with the project's patches from
`Source/anykyty-patches/` (also in the package's `licenses/anykyty-patches/`; each changed file says so) (GPL-2.0, with the
third-party components it links, whose license texts are in the package's `licenses/third-party/`), the MinGW-w64
runtime DLLs (GCC runtime library exception; winpthreads: MIT-style) and the Noto Sans fonts (SIL OFL 1.1). Its
`SOURCE.txt` names the exact source of each. `Source/launcher/SelfUnwrap.cs` is a C# port of AnyKyty's
`tools/unwrap_self.py` (GPL-2.0). The package contains no game files.

| Project | Use | License |
|---|---|---|
| [PlayroomNative](https://github.com/KakaoXI/PlayroomNative) by KakaoXI and contributors | the project this one is built on: launcher, conversion, game patches and engine patches `0001`–`0021` | GPL-2.0-only |
| [AnyKyty](https://github.com/simnJS/AnyPS5/tree/AnyKyty) (simnJS/AnyPS5, branch `AnyKyty`) | runtime: relinker, system libraries, Kyty graphics core; built from source | GPL-2.0 |
| [AnyPS5](https://github.com/boykopovar/AnyPS5) by boykopovar and contributors | upstream of AnyKyty's relinker and system libraries | GPL-2.0-only |
| [KytyPS5](https://github.com/KytyPS5/KytyPS5) / Kyty by InoriRus and contributors | upstream of AnyKyty's graphics core and source of the DualSense USB and Bluetooth speaker implementation in patch `0010` | GPL-2.0 |
| [AstroHybrid](https://github.com/imnotsharingmyname/pcportastrobot) | DualSense speaker activation and automatic player-1 assignment used as references for patch `0010` | see the project |
| [Kestrel](https://github.com/Yugendren/Kestrel) by yugendren | source of the timestep patch data ported to `Source/patches/PPSA01325.toml` | GPL-2.0 |
| [KytyPS5/ext-ffmpeg-core](https://github.com/KytyPS5/ext-ffmpeg-core) | FFmpeg static libraries required by AnyKyty's build (downloaded, SHA-256 verified) | FFmpeg: LGPL/GPL, see the release |
| [WinLibs](https://winlibs.com/) GCC, [llvm-mingw](https://github.com/mstorsjo/llvm-mingw) (LLVM) | toolchain (downloaded, SHA-256 verified); LLVM's C++ library is linked into `kyty_gpu.prx` | GPL with runtime exception; Apache-2.0 with LLVM exception |
| [Packwright](https://github.com/itsmemac/Packwright) | optional tool to extract your own package (not used by the scripts) | GPL-3.0 |
| [ZArchive](https://github.com/Exzap/ZArchive) by Exzap, [zstd](https://github.com/facebook/zstd) | `runtime/zarextract.exe` (Source/zar) reads dumps packed as `.zar`; linked from AnyKyty's copies | MIT-0; BSD-3-Clause |
| [Noto Sans](https://github.com/notofonts/notofonts.github.io) | system-font substitutes (downloaded by `install.ps1`, included in the release package) | SIL Open Font License 1.1 |
| [Capstone](https://www.capstone-engine.org/) (Python) | optional, used by `Tools/disasm.py` | BSD-3-Clause |

## Code taken from AnyPS5 after the pinned commit

Patches `0022` and `0023` include or build on these changes from [simnJS/AnyPS5](https://github.com/simnJS/AnyPS5)
(GPL-2.0), made after the pinned commit:

| Author | Commits |
|---|---|
| klosixgaming-arch | `3092fd0eb3` `2a4c8fb2be` `d239021c0e` `7a496f9624` `fedb363e00` `c33cabb4f2` `e0804fd54f` `f00744ee5d` `ddbdc6f8f8` `d071f5f02f` `552c076a` |
| fogydes | `d62f9abdb5` `b14f9f2b51` `15c5749a6b` `9bd482c165` `23233eada2` |
| simnJS (Simon) | `1ffad37603` `859bbc38cb` and the parallel file loader |
| gurtgg | `b6294da7` |

Astro's Playroom is © Sony Interactive Entertainment. This project is not affiliated with or endorsed by Sony
Interactive Entertainment or Team ASOBI.

## NVIDIA DLSS and Streamline

DLSS support (patches `0005`–`0007`, by miomjon, GPL-2.0) loads NVIDIA's `nvngx_dlss.dll` at run time, and the
experimental Frame Generation loads NVIDIA Streamline's DLLs. These files are NVIDIA's, under NVIDIA's licenses; they
are not in this repository or its packages. The player gets them from NVIDIA; the launcher only opens NVIDIA's page. A build with `-StreamlineSdk` compiles against
the headers of the NVIDIA Streamline SDK 2.14.1, which is under an MIT-style license (`license.txt` in that SDK).
