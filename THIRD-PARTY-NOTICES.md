# Third-party software

## FFmpeg

The downloads bundle the unmodified FFmpeg Windows x64 GPL executable N-131207-gda8c815cd5, built on 2026-12-30 by FFmpeg-Builds. Copyright the FFmpeg developers and the authors of its dependencies. The included build is distributed under GPL version 3. See [license text](licenses/FFmpeg-GPL-3.0.txt).

- FFmpeg source revision — https://github.com/FFmpeg/FFmpeg/tree/da8c815cd5
- Source ZIP — https://github.com/FFmpeg/FFmpeg/archive/da8c815cd5.zip
- Upstream binary release — https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/tag/autobuild-2026-12-30-12-43
- Build recipes, patches and dependency source revisions — https://github.com/FFmpeg-Builds/FFmpeg-Builds/tree/f9657781b2b015692f7de1cbb54cb5a8301eb323
- Each script in `scripts.d` identifies its dependency source and revision. `download.sh` retrieves dependency sources into the upstream build cache. The build's README documents the Docker build process for the `win64 gpl` target.

The release's `FFmpeg-Source-and-Build.zip` includes the FFmpeg source snapshot and upstream build recipes and patches. Dependency sources are identified by the pinned recipes and upstream repository links above. Run `ffmpeg.exe -version` to inspect the configuration of the bundled executable.

## PresentMon

PresentMon 2.6.1 x64. Copyright Intel Corporation. Distributed under the [MIT license](licenses/PresentMon-MIT.txt).

- Source and release — https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1
- Source snapshot — https://github.com/GameTechDev/PresentMon/tree/v2.6.1

## Installer

The setup program is compiled using NSIS 3.0.4.1. The NSIS notice is included in `licenses/NSIS-COPYING.txt`. Its source is available from https://nsis.sourceforge.io/Download and the compiler distribution is pinned in `Build.ps1`.

## Rust standard library

SnakeUI.dll includes the Rust standard library, distributed under MIT or Apache-2.0. See [Rust's MIT license](licenses/Rust-MIT.txt) and [upstream source](https://github.com/rust-lang/rust).

## Snake

Snake's Rust, C# and C++ files, setup script, generated snake icon, and documentation are included in the source repository. `src/IconMaker.cs` builds Windows icon sizes from the generated cobra artwork in `docs/cobra.png`. Snake is independent of D3DGear and contains no D3DGear binaries or source.
