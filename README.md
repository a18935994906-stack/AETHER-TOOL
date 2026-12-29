# AETHER TOOL

**Beyond the Bootloader.**  
Android Device Engineering Suite.

A Windows desktop workbench for Android device engineering and maintenance. AETHER TOOL is organized around graphical task workspaces instead of exposing raw command-line tools to the user.

## v0.3.0 Windows x64 Preview

**Latest verified CI build before the mirror download change: Run #138 passed**

- Target: Windows x64
- UI: .NET 10 / WPF
- Packaging: self-contained, single-file EXE
- Build: [GitHub Actions run #138](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52356444594)
- Artifact: `AETHER-TOOL-Windows-x64-preview` (Artifact ID `18076506088`, expires 2027-01-11)
- Artifact ZIP SHA-256: `a58c700a30181894b7bf7d280e8bddb50cdcdf1b26a29f0b908409ac946e64ac`

Run #138 completed the source audit, .NET 10 restore, WPF Release build, all 45 xUnit tests, self-contained single-file publish, checksum generation and artifact upload before the domestic download feature. CI validates compilation and packaging, not physical-device behavior.

## Network behavior

The Community preview has no account, backend, license-key check, telemetry, auto-update check or background download. In Settings, after accepting the Android SDK license and clicking the download button, it downloads the pinned Windows Platform-Tools 37.0.3 archive from one fixed Tencent Cloud mainland mirror URL. It checks the full archive against a pinned SHA-256 before passing it to the existing safe ZIP importer. A failed or mismatched download is not imported, and the temporary ZIP is deleted. Local ZIP and directory imports remain available. The app does not follow redirects or contact other download hosts.

For an ADB probe, AETHER uses a temporary server on a loopback-only port, disables ADB mDNS discovery, and attempts to stop that isolated server after the scan; it does not attach to or stop the user's normal ADB server. A user-supplied or downloaded executable is not sandboxed, so the package must come from a source the user trusts. CI build jobs use GitHub-hosted infrastructure, but that does not add background network behavior to the published EXE.

The `feat/integrated-platform-tools` branch adds Windows USB and driver diagnostics, read-only QDL detection and local diagnostic report history. Run #138 verifies that source line before the domestic download change. The branch has not been merged or tested with a physical device.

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
- Settings workflow to download the pinned Platform-Tools 37.0.3 package from the Tencent Cloud mainland mirror or import a user-provided ZIP / directory.
- Fixed URL, fixed archive size and pinned SHA-256 validation before the downloaded package reaches the safe ZIP importer.
- Content-fingerprinted staging under `%LOCALAPPDATA%\AETHER TOOL`, copying only adb.exe, fastboot.exe, adjacent DLLs, NOTICE / LICENSE files and source.properties.
- SHA-256 manifest generation and composite resolution of user-staged tools before bundled tools.
- xUnit coverage for ADB/Fastboot output parsing and ToolResolver hash/path/manifest validation.
- Read-only ADB discovery through `adb devices -l` and Fastboot discovery through `fastboot devices`.
- Windows USB PnP discovery with ADB, Fastboot and Qualcomm 9008 classification plus driver-state details.
- A read-only Qualcomm QDL list probe when the packaged host utility is available.
- A local backup-directory setting with saved aggregate diagnostic reports and history; no personal-file copy or restore.
- Windows x64 CI build, self-contained single-file publish and SHA-256 generation.

## Not included / not implemented

- ADB and Fastboot host binaries are not bundled in this preview. Their manifest hashes are intentionally empty until the user completes the mirror download or imports a local package; the staged files are then verified before execution.
- Qualcomm 9008 detection uses Windows USB PnP metadata. QDL is limited to list-only detection; no programmer profiles or hardware compatibility are included.
- No device-specific Firehose programmer profiles are included.
- No partition read/write, flashing, erasing, rebooting, booting, GPT editing or XML execution is exposed.
- The application does not install USB drivers. The pinned download verifies archive bytes against the recorded upstream SHA-256; local ZIP / directory import verifies staged files but does not authenticate the archive's origin. Imported executables are not sandboxed.
- No physical-device compatibility or Windows DPI test is claimed yet.

A successful CI build validates compilation and packaging only; it does not validate hardware support. The public preview still omits ADB/Fastboot executables and deliberately leaves their bundled hashes empty, so a user must download the pinned package or import a local one before protocol probes can run. Windows USB PnP diagnostics run independently and can still identify recognized interfaces and driver problems. Saved history contains aggregate diagnostic status only; personal files are not copied or restored. No physical-device compatibility is claimed.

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
- The Community build has no background internet behavior; the only application download is the explicit, pinned Tencent Cloud Platform-Tools action in Settings.
