# Contributing to NanoBlox

Thanks for your interest in improving **NanoBlox**! Please review the architecture boundaries below before opening a pull request.

## Hard Technical Boundaries

1. **Strict C# 5 Compatibility (`csc.exe` 4.8 Inbox)**
   NanoBlox intentionally compiles with `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` with **zero NuGet dependencies or external SDKs**. Every `.cs` file must strictly follow C# 5 syntax:
   - Use `string.Format(...)` instead of `$""` string interpolation.
   - Use explicit `!= null` checks instead of `?.` or `??=`.
   - Declare `out` variables before `TryParse` / `TryGetValue`.
   - Use `using (...) { ... }` blocks instead of `using var`.
   - Avoid `nameof`, expression-bodied members (`=>`), auto-property initializers, tuples, `record`, and pattern matching.

2. **Official FastFlag Allowlist Only**
   Never add unallowlisted or experimental FastFlags to `FastFlagAllowlist.AllowedFlags` unless verified against Roblox's official local `ClientAppSettings.json` allowlist.

3. **Zero Injection & Zero Credentials**
   - Never inject DLLs, hook functions, read/write Roblox process memory, or modify `PlatformContent` files inside Roblox's installation directory.
   - Never read or request `.ROBLOSECURITY` cookies or account credentials.
   - Keep all Windows tweaks non-admin (`HKCU`) and strictly reversible with backups.

4. **Isolated Unit Tests**
   Every unit test in `tests\NanoBloxTests.cs` must run exclusively inside temporary directories (`Path.GetTempPath()`) and isolated `HKCU\Software\NanoBloxUnitTest_*` subkeys—never touching real user configs, registry keys, or running processes.

## Building & Testing Locally

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Verify that both `NanoBlox.exe` and `NanoBlox.Tests.exe` compile with **0 warnings** (`/warn:4`) and all unit tests pass before submitting a PR.
