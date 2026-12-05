# Security & Anti-Cheat Policy

## Hyperion & Safety Guarantees

NanoBlox is designed as a **100% read-only / configuration-level** wrapper around the official signed `RobloxPlayerBeta.exe`:

- **No Memory or Binary Tampering**: NanoBlox never modifies `RobloxPlayerBeta.exe`, `PlatformContent`, shaders, or Roblox process memory.
- **Standard Win32 Process APIs Only**: Priority (`PriorityClass`), EcoQoS (`SetProcessInformation`), Memory Priority (`MEMORY_PRIORITY_NORMAL`), and I/O Priority use documented OS scheduling APIs external to the game process.
- **Official Allowlist Only**: All generated FastFlags are strictly checked against `FastFlagAllowlist.AllowedFlags` before writing `ClientAppSettings.json`.
- **Zero Credential Access**: NanoBlox never accesses `.ROBLOSECURITY`, browser cookies, or Roblox login tokens.
- **Non-Admin & Reversible**: All Windows registry adjustments live strictly under `HKEY_CURRENT_USER` and generate automatic JSON backups (`protocol_backup.json`, `windows_gaming_backup.json`, and `GlobalBasicSettings_13.xml.nanoblox.bak`) prior to modification.

## Reporting a Vulnerability

If you discover a security bug, unsafe file/registry handling, or unintended privilege issue:

1. **Do not** open a public issue with exploit details.
2. Open a private GitHub Security Advisory on the repository (or contact the maintainer privately) with reproduction steps and affected file paths.
3. We will acknowledge reports promptly and ship a verified patch with regression tests.
