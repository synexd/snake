<p align="center"><img src="docs/snake-icon.png" width="112" height="112" alt="Snake logo"></p>
<h1 align="center">Snake V2</h1>
<p align="center"><strong>A lightweight game and desktop recorder for Windows.</strong></p>
<p align="center">Hardware encoding · 60 fps capture · Rust-rendered interface</p>

<p align="center">
<a href="https://github.com/synexd/snake/releases/latest/download/Snake-Setup.exe"><img alt="Download installer" src="https://img.shields.io/badge/Download-Installer-55c84a?style=for-the-badge"></a>
<a href="https://github.com/synexd/snake/releases/latest/download/Snake-Portable-x64.zip"><img alt="Download portable ZIP" src="https://img.shields.io/badge/Download-Portable_ZIP-2584d8?style=for-the-badge"></a>
</p>
<p align="center">
<a href="https://github.com/synexd/snake/releases"><img alt="Latest release" src="https://img.shields.io/github/v/release/synexd/snake"></a>
<img alt="Windows x64" src="https://img.shields.io/badge/platform-Windows_x64-0078D4">
<a href="LICENSE"><img alt="GPL version 3" src="https://img.shields.io/badge/license-GPLv3-blue"></a>
</p>

![Snake recording settings](docs/recording.png)

## Choose your version

| [V2 · Modern](https://github.com/synexd/snake/releases/tag/v2.0.0) | [V1 · Classic](https://github.com/synexd/snake/releases/tag/v1.0.0) |
| --- | --- |
| Larger borderless window, animated crystals and light mode | Compact Windows properties layout |
| [Installer](https://github.com/synexd/snake/releases/download/v2.0.0/Snake-Setup.exe) · [Portable ZIP](https://github.com/synexd/snake/releases/download/v2.0.0/Snake-Portable-x64.zip) | [Installer](https://github.com/synexd/snake/releases/download/v1.0.0/Snake-Setup.exe) · [Portable ZIP](https://github.com/synexd/snake/releases/download/v1.0.0/Snake-Portable-x64.zip) |

The versions use separate settings and installation folders. Run one at a time to avoid shortcut conflicts.

## Get started

1. Download the **installer** for a normal installation with optional desktop and Start menu shortcuts.
2. Or download the **portable ZIP**, extract the entire archive into a folder, and double-click **Snake.exe**. Keep the included EXE and DLL files together.
3. Open your game in windowed or borderless fullscreen mode, then press **F8** to start recording. Press **F8** again to save.
4. Find your movie in **Videos**, or use **Record Movie → Open**.

Requires 64-bit Windows, .NET Framework 4.8 or later, and a compatible graphics driver. Windows 11 is the tested platform. Windows 10 22H2 support depends on available capture APIs and drivers. The downloads are unsigned.

## Features

| Feature | Included |
| --- | --- |
| Capture | Foreground game/window, desktop monitor, or selected region |
| Video | Hardware H.264/HEVC options, fast x264 fallback, configurable frame rate and resolution |
| Sound | WASAPI playback, microphone, game-only audio, push-to-talk |
| Files | MP4, MKV, MOV, OpenDML AVI; merged audio, separate tracks, or separate audio files |
| Replay | Approximately the last minute saved when the buffer stops |
| Tools | Screenshots, PresentMon FPS overlay, benchmark reports and CSV |
| Extras | Three image/camera overlay slots, RTMP/RTMPS broadcast, optional local archive |
| Interface | Dark and light themes, global hotkeys, notification-area controls |

Hardware detection displays each user's own processor, GPU, RAM and display information. Recommended recording settings are selected locally.

## New in V2

- Drag the Snake logo or the page heading to move the window. Use **Ctrl + 1–7** to switch sections.
- Rust draws the navigation, animation, switches and buttons. C# hosts Windows controls and coordinates capture. Native C++ handles audio and timing.
- Ambient animation pauses while capturing or in the background. Select **General → Reduce motion** for a static layout.
- Game capture checks the window's owning process. Replay mode reserves space for both the rolling buffer and the final file.

## Designed for modest PCs

Snake defaults to a conservative 720p60 profile, hardware H.264 when available, stereo AAC, and no microphone. GPU capture and resizing keep the default path light. The AMD path performs color conversion on the GPU.

Leave media overlays and the burned-in frame counter disabled for the lowest overhead. If a game saturates the GPU, limit its frame rate to leave headroom for capture.

Performance depends on the game, GPU load and drivers. A 60 fps file can contain repeated source frames. No controlled comparison with OBS or D3DGear has been performed.

## Shortcuts

| Shortcut | Action |
| --- | --- |
| F8 | Start / stop recording |
| F7 | Save a screenshot |
| F6 | Toggle the FPS overlay |
| F9 | Start / stop benchmarking when enabled |

Shortcuts are customizable. Close other recorders that use the same keys. Game capture may freeze or show black for protected, minimized or exclusive fullscreen windows. Try borderless mode or select Desktop capture.

## Privacy

Snake has no added analytics or telemetry. Recordings and hardware detection stay on the computer. Broadcasting sends the selected capture to the destination configured by the user.

Stream keys are excluded from saved settings. A key is visible to local process inspection tools while broadcasting. Desktop capture includes everything visible on the selected monitor. Portable mode still stores preferences in the user's local application-data folder.

## Build

Install Visual Studio or Build Tools with **Desktop development with C++**, a Windows 11 SDK, and .NET Framework 4.8. Use PowerShell 7, Git for Windows and stable Rust for x86_64-pc-windows-msvc. The Rust renderer uses the standard library and Windows APIs.

```powershell
git clone https://github.com/synexd/snake.git
cd snake
.\Build.ps1
```

The build verifies pinned dependency hashes and produces the installer in `dist`. [Package-Release.ps1](Package-Release.ps1) creates the portable ZIP from the build output.

```powershell
.\Build.ps1 -Tests
.\build\Layout.exe
.\tests\Measure.ps1 -Seconds 45
```

The timing fixture opens its own Direct3D window and checks timestamp changes in the recording. See [testing notes](docs/TESTING.md) for the scope of verification.

## Documentation and support

- [Recording guide](Snake%20Help.txt)
- [Third-party software and sources](THIRD-PARTY-NOTICES.md)
- [Report a reproducible issue](https://github.com/synexd/snake/issues)

Snake is independently implemented and unaffiliated with D3DGear. It uses Windows Graphics Capture. Special VR capture and multiple simultaneous streaming destinations are outside this release.

## License

Snake source code is distributed under the [GNU GPL version 3](LICENSE). FFmpeg and PresentMon retain their own copyrights and licenses. Their source locations and build information are listed in [third-party notices](THIRD-PARTY-NOTICES.md).
