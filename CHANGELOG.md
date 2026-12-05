# Changelog

All notable changes to **NanoBlox** will be documented in this file.

## [1.0.0]

Initial public release of **NanoBlox**.

### Highlights
- **Single-Binary Architecture**: Built directly against the Windows .NET Framework 4.8 inbox runtime (~211 KB `.exe`, zero external dependencies, non-admin `asInvoker`).
- **4-Tab Dark UI (`Launch`, `Graphics`, `Boost`, `System`)**: Hardware-aware presets (`Max FPS`, `Competitive`, `Balanced`), **Auto-Tune**, Quick Join by Place ID or URI, and live FastFlag JSON preview.
- **18 Allowlisted FastFlags + Safe XML Sync**: Verified `ClientAppSettings.json` emission plus `GlobalBasicSettings_13.xml` syncing with automatic `.nanoblox.bak` backups.
- **Reversible Live Session Engine**:
  - `0.5ms` sub-millisecond timer resolution (`NtSetTimerResolution`) strictly while Roblox runs.
  - Automatic High-Performance power plan switcher with restore on exit.
  - Win32 Process Priority, EcoQoS disable, Memory Priority (`SetProcessInformation`), and I/O Priority (`NtSetInformationProcess`) optimization.
  - Continuous background RAM guard and background app / crash handler throttling on a `0%` CPU kernel wait loop.
  - Wi-Fi Low-Latency Streaming Mode (`wlanapi.dll`) during active gameplay.
- **Live Server Region Guard**: Read-only log monitor resolving active `UDMUX` server endpoints against your preferred region (`NA`, `EU`, `SA`, `APAC`, `Any`).
- **System & Safe Cleaner**: Reversible `roblox-player:` / `roblox:` protocol handler registration, official client updater integration, and safe cache/shader cleaner that strictly preserves the active Roblox player version and all Studio installations.
