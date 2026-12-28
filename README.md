# AETHER TOOL

**Beyond the Bootloader.**  
Android Device Engineering Suite.

A Windows desktop workbench for Android device engineering and maintenance. AETHER TOOL is organized around graphical task workspaces instead of exposing raw command-line tools to the user.

## v0.3.0 Windows x64 Preview

**Latest verified CI build: Run #81 passed**

- Target: Windows x64
- UI: .NET 10 / WPF
- Packaging: self-contained, single-file EXE
- Build: [GitHub Actions run #81](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52196410401)
- Artifact: `AETHER-TOOL-Windows-x64-preview` (Artifact ID `18011115468`)
- Published EXE SHA-256: `e512b60ff73d95e49892bb4a5ec51c106bde0cd3903fa7d82bb1392d09bee1e3`

Run #81 completed source audit, restore, WPF build, xUnit tests, publish, checksum generation and artifact upload. The downloaded ZIP digest matches the GitHub artifact digest, and the EXE hash matches the included checksum file. The preview archive contains no PDB debug-symbol file.

## Offline Community policy

The Community preview is a local desktop tool. It has no account, backend, license-key check, telemetry, auto-update check, background download or application-to-internet feature. ADB / Fastboot packages are imported only from a user-selected local ZIP or directory. For an ADB probe, AETHER uses a temporary server on a loopback-only port, disables ADB mDNS discovery, and attempts to stop that isolated server after the scan; it does not attach to or stop the user's normal ADB server. The app may briefly use localhost IPC, but does not intentionally contact an internet host or discover wireless-debugging devices. A user-supplied executable is not sandboxed, so package origin still matters. CI build jobs use GitHub-hosted infrastructure, but that does not add network code to the published EXE.

The `feat/integrated-platform-tools` branch currently replaces the earlier online installer experiment with bounded local ZIP import and folder import. This refactor is pending CI validation; the latest verified release remains Run #81 until a new run succeeds.

## Current workspaces

1. Home overview
2. Device management
3. Fastboot / FB
4. Qualcomm EDL / 9008
5. Backup & history
6. Settings

The UI contains separate content surfaces for all six workspaces rather than reusing the Home dashboard. Run #52 compiled and validated this change. The Home page includes connection status cards, a read-only device probe action and recent activity entries.

## Implemented

- WPF shell with six workspace navigation entries.
- Dark graphite / cool-blue interface foundation.
- MVVM property notification and asynchronous command helper.
- Background process runner using discrete argument tokens and no shell execution.
- Process timeout handling and process-tree termination.
- Local tool manifest with normalized-path checks and SHA-256 verification.
- Explicit unavailable/partial/completed probe states, so missing tools cannot be reported as zero connected devices.
- Independent ADB/Fastboot probe handling; a failure to start one tool does not block the other probe.
- ADB status distinguishes authorized, unauthorized and offline rows.
- Service-level xUnit tests for missing tools, partial probes, unauthorized devices and tool-start failure.
- Optional Settings workflow to import a user-provided Platform-Tools ZIP or directory for local device testing.
- Content-fingerprinted staging under `%LOCALAPPDATA%\AETHER TOOL`, copying only adb.exe, fastboot.exe, adjacent DLLs, NOTICE / LICENSE files and source.properties.
- SHA-256 manifest generation and composite resolution of user-staged tools before bundled tools.
- xUnit coverage for ADB/Fastboot output parsing and ToolResolver hash/path/manifest validation.
- Read-only ADB discovery through `adb devices -l` and Fastboot discovery through `fastboot devices`.
- Windows x64 CI build, self-contained single-file publish and SHA-256 generation.

## Not included / not implemented

- ADB and Fastboot host binaries are not bundled in this preview. Their manifest hashes are intentionally empty, so device probing reports that the tools are not ready until approved binaries are staged and verified.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
- No device-specific Firehose programmer profiles are included.
- No partition read/write, flashing, erasing, rebooting, booting, GPT editing or XML execution is exposed.
- The application does not install USB drivers. Local ZIP / directory import does not download binaries or independently authenticate their origin; import only a Platform-Tools package obtained from a source you trust. SHA-256 protects the staged bytes against later modification, but does not prove where the original package came from.
- No physical-device compatibility or Windows DPI test is claimed yet.

A successful CI build validates compilation and packaging only; it does not validate hardware support. The public preview still omits the ADB/Fastboot executables and deliberately leaves their bundled hashes empty. The new Settings import path lets a user stage their own tools locally; until a valid package is imported, the app cannot enumerate a physical device. These changes improve diagnostic accuracy but are not evidence of successful USB hardware detection.

## Build locally

On Windows x64 with the .NET 10 SDK:

```powershell
dotnet restore .\Aether.Tool.sln
dotnet build .\Aether.Tool.sln -c Release --no-restore
dotnet publish .\Aether.Tool\Aether.Tool.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\artifacts\preview
```

## Product principles

- The UI adapts to the user; the user should not need to operate raw host commands.
- Tools must be present in the application package and verified before execution.
- Device-specific payloads must be matched to a verified device profile.
- Unsupported capabilities must be labeled as unavailable, not presented as working controls.
- The Community build has no background internet behavior; all tool acquisition is an explicit local-file import.
