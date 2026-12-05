<p align="center">
  <img src="assets/banner.png" alt="NanoBlox — Native Roblox Performance Engine" width="840" />
</p>

<h1 align="center">NanoBlox</h1>

<p align="center">
  <strong>Ultra-lightweight (~211 KB), zero-dependency native Windows performance engine for Roblox.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/OS-Windows%2010%20%2F%2011%20x64-0ea5e9?style=flat-square" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/.NET-4.8%20Inbox%20(Zero%20Deps)-3b82f6?style=flat-square" alt=".NET 4.8 Inbox" />
  <img src="https://img.shields.io/badge/Binary-~211%20KB%20Single%20EXE-10b981?style=flat-square" alt="Single EXE" />
  <img src="https://img.shields.io/badge/Tests-19%2F19%20Passing-10b981?style=flat-square" alt="19/19 Tests Passing" />
  <img src="https://img.shields.io/badge/Anti--Cheat-100%25%20Hyperion--Safe-10b981?style=flat-square" alt="Hyperion-Safe" />
  <img src="https://img.shields.io/badge/Admin-Not%20Required-6366f1?style=flat-square" alt="No Admin Required" />
  <img src="https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square" alt="MIT License" />
</p>

---

**NanoBlox** is a single-binary, non-admin native launcher and session optimizer built directly against Windows' built-in .NET Framework 4.8 runtime—no Electron, no WebView2, no WPF overhead, and **0% idle background CPU**. Every optimization is reversible and designed around Roblox's official FastFlag allowlist and Hyperion integrity rules.

<p align="center">
  <img src="assets/screenshot-dashboard.png" alt="NanoBlox Dark UI Dashboard" width="860" />
</p>

---

## Why NanoBlox?

| Capability | Vanilla Roblox Launcher | Heavy Bootstrappers / Apps | **NanoBlox** |
| :--- | :--- | :--- | :--- |
| **Executable Footprint** | Multi-process installer + WebView2 | 12+ MB binary / heavy UI runtime | **~211 KB single `.exe`** (with embedded icon) |
| **Idle Background CPU** | Telemetry / background updates | Optional tray watchers | **0.00% CPU kernel wait** (or 0 MB instant exit) |
| **FastFlag Compliance** | Manual JSON edits wiped on update | Often exposes ignored legacy flags | **100% Official Allowlist verified** (18/18 flags) |
| **0.5ms Timer + Power Plan** | Not managed | Not managed | **Auto-acquired in-game, auto-restored on exit** |
| **Memory & I/O Guard** | None | None | **Demotes background hogs (`Memory`/`I/O`) + 60s trim** |
| **Wi-Fi Spike Protection** | Periodic 60s background scans | Not managed | **`wlanapi.dll` Media Streaming Mode while playing** |
| **Live Server Region Guard** | Blind auto-match | Extension/cookie required | **Zero-injection read-only log region inspector** |
| **Coexistence & Reversibility** | Default handler | Overwrites handler | **Syncs alongside Bloxstrap or backs up handler** |

---

## Features

### 1. Zero-Bloat Headless Launch & Reversible Session Engine
- **Fast-Path CLI Routing**: Passing a `roblox-player:` / `roblox:` URI or CLI flag bypasses WinForms entirely, applies optimizations in milliseconds, spawns `RobloxPlayerBeta.exe`, and either exits immediately (**0 MB RAM overhead**) or enters a **0.00% CPU** kernel `WaitForExit()` guard.
- **0.5ms Sub-Millisecond Timer Resolution**: Uses `NtSetTimerResolution` (with `timeBeginPeriod(1)` fallback) strictly while Roblox runs.
- **Temporary High-Performance Power Plan**: Automatically switches Windows from *Balanced* to *High performance* (or *Ultimate Performance*) during gameplay via `powrprof.dll` and restores your exact previous plan on exit.
- **Win32 Memory & I/O Priority Engine**: Enforces `MEMORY_PRIORITY_NORMAL` on `RobloxPlayerBeta.exe` while demoting `RobloxCrashHandler.exe` and background helpers (`Discord`, `Spotify`, `Medal`, `steamwebhelper`, `msedgewebview2`, `SearchApp`, `OneDrive`, `Widgets`) to `MEMORY_PRIORITY_VERY_LOW` (`SetProcessInformation`), `Very Low` I/O priority (`NtSetInformationProcess`), and EcoQoS—auto-restored when Roblox closes.
- **Continuous RAM Guard**: Trims non-Roblox background working sets (`EmptyWorkingSet`, protecting `RobloxPlayerBeta`, `dwm`, `explorer`, and `NanoBlox`) and checks available RAM every 60 seconds during `WaitForExit(60000)`.
- **Wi-Fi Low-Latency Streaming Mode**: Uses `wlanapi.dll` (`wlan_intf_opcode_media_streaming_mode`) while Roblox runs to suppress Windows' background Wi-Fi channel scan spikes.

### 2. Live Server Region Guard
- **Zero-Injection Log Monitor**: Reads `%LOCALAPPDATA%\Roblox\logs\*_Player_*_last.log` (read-only `FileShare.ReadWrite`, zero memory injection) and resolves the active server's `UDMUX` IP location.
- **Region Mismatch Indicator**: Compares your live server country against your preferred region (`NA`, `EU`, `SA`, `APAC`, `Any`) and displays `LOCAL ✓` or `OUT OF REGION`, with an optional 3-second auto-watcher.

### 3. 100% Allowlist-Verified FastFlags, XML Sync & Safe Cleaner
- **Official Allowlist Only**: Emits exclusively the 18 FastFlags officially accepted by Roblox's local `ClientAppSettings.json` allowlist (`D3D11`/`Vulkan`/`OpenGL` API preference, `TextureQualityOverride`, `ForceMSAASamples`, `CSGLevelOfDetailSwitchingDistance`, `FRMQualityLevelOverride`, grass disable, `PauseVoxelizer`, `GraySky`, `AltEnterFullscreen`, `DisableDPIScale`).
- **Safe `GlobalBasicSettings_13.xml` Sync**: Updates `FramerateCap`, `Fullscreen`, `SavedQualityLevel`, `GraphicsQualityLevel`, `ReducedMotion`, `VREnabled`, and `MicroProfilerWebServerEnabled` while preserving sensitivity, volume, and creating a `.nanoblox.bak` backup.
- **Non-Admin Per-User Windows Gaming & DWM Tweaks**: High-Performance GPU routing (`UserGpuPreferences`), AppCompat FSO/High-DPI flags, Game Mode ON / Xbox GameDVR OFF, and optional `EnableTransparency = 0`—all backed up to `%LOCALAPPDATA%\NanoBlox\windows_gaming_backup.json` with one-click restore.
- **Safe Cache & Shader Cleaner**: Reclaims stale player-only `version-*` directories, `Downloads`, `logs`, `OTAPatchBackups`, temp captures, and NVIDIA `DXCache` while **strictly protecting your active Roblox player version and all Roblox Studio versions**.

---

## Performance Presets

| Preset | Gray Sky | Textures | FRM | Voxelizer | FPS Cap | Fullscreen | Memory/IO + Wi-Fi + RAM Guard |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Max FPS** | On | `0` (Lowest) | `1` | Paused | `240` | True | Enabled |
| **Competitive** *(Default)* | Off | `0` (Lowest) | `1` | Active | `240` | True | Enabled |
| **Balanced** | Off | Native | Auto | Active | `144` | Windowed | Off (0 MB Instant Exit) |
| **Auto-Tune** | Off | Auto-Tuned | Auto | Auto | Hz-Tuned | True | Auto-Tuned to CPU / RAM / Wi-Fi |

---

## Quick Start

1. Download **`NanoBlox.exe`** from the [Releases](../../releases) page (or build from source below).
2. Run `NanoBlox.exe` (no installation or administrator rights required).
3. Select **Auto-Tune** (or choose **Max FPS**, **Competitive**, or **Balanced**).
4. Click **Apply Settings** (works cleanly alongside existing protocol handlers) or **Launch Roblox**.

---

## CLI Usage

```text
NanoBlox.exe                       Open the 4-tab settings UI (Launch, Graphics, Boost, System)
NanoBlox.exe --app                 Headless launch official Roblox desktop app (--app)
NanoBlox.exe --play <placeId>      Headless launch any Place ID via regional matchmaker
NanoBlox.exe --server <pid> <jid>  Join a specific Place ID + server Job ID
NanoBlox.exe --launch <uri>        Headless launch via roblox-player: or roblox:// URI
NanoBlox.exe --boost               Boost running Roblox + attach 0%-CPU session watcher
NanoBlox.exe --boost-once          One-shot boost running Roblox + RAM trim (0 MB exit)
NanoBlox.exe --apply               Sync FastFlags, XML settings, and OS prefs without launching
NanoBlox.exe --register            Register NanoBlox as roblox-player/roblox handler (backs up previous)
NanoBlox.exe --unregister          Restore previous protocol handler from backup
NanoBlox.exe --version             Display installed version
NanoBlox.exe --help                Show CLI usage dialog
```

---

## Building From Source

NanoBlox compiles with zero external SDKs or NuGet packages using the inbox .NET Framework 4.8 C# compiler on Windows 10/11:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This compiles `dist\NanoBlox.exe` (with embedded icon, manifest, and assembly metadata), compiles `dist\NanoBlox.Tests.exe`, runs all **19 isolated unit tests**, and prints the resulting SHA-256 checksum.

---

## Safety, Anti-Cheat & Privacy

- **100% Hyperion-Safe**: Never patches, hooks, or injects into `RobloxPlayerBeta.exe`, never alters `PlatformContent` assets or shaders, and never attempts to bypass Roblox's FastFlag allowlist.
- **Zero Account Tokens**: Never reads, stores, or transmits your `.ROBLOSECURITY` cookie or credentials.
- **Reversible Per-User Changes Only**: Does not request UAC elevation and creates automatic backups before modifying `GlobalBasicSettings_13.xml`, protocol handlers, Windows Game Mode/GameDVR, or transparency preferences.

See [SECURITY.md](SECURITY.md) and [CONTRIBUTING.md](CONTRIBUTING.md) for details.

---

## License & Disclaimer

Licensed under the [MIT License](LICENSE).  
NanoBlox is an independent open-source utility and is not affiliated with, endorsed by, or sponsored by Roblox Corporation.
