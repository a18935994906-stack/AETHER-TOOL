# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Explicit mainland Platform-Tools download — implementation in progress

PR #1 now supports a user-triggered Windows Platform-Tools 37.0.3 download from Tencent Cloud's mainland Android SDK mirror, alongside local ZIP and directory imports. The app does not bundle or silently update ADB / Fastboot.

- The downloader is limited to one fixed HTTPS URL, rejects redirects, checks the exact archive length and verifies a pinned SHA-256 before calling the safe ZIP importer. The static audit rejects common network APIs everywhere else and rejects unreviewed NuGet dependencies in the app project.
- The Settings action is disabled until the user checks the Android SDK license acceptance box. Download starts only after an explicit click; a failed or incomplete package is discarded.
- ZIP import is constrained to the `platform-tools/` root, with a 100 MB archive limit, 512-entry limit, 50 MB per-entry limit and 200 MB expanded-content limit. It rejects traversal, duplicate names, nested payloads and symlinks / reparse points.
- Downloaded or locally selected files are staged through the existing SHA-256 package manager. Per-file hashes protect staged bytes against later modification.
- Each ADB probe uses a temporary loopback-only server port, passes `ADB_MDNS=0`, and attempts to stop that isolated server with `kill-server`. It does not intentionally discover wireless-debugging devices or stop the user's default ADB server.
- The application still launches user-supplied ADB / Fastboot executables; these are not sandboxed. This source-level audit cannot prove arbitrary imported binaries have no independent network behavior.
- The build process itself uses GitHub Actions and downloads build dependencies on the hosted runner; this is not runtime networking by the published EXE.

**Status:** The downloader source is being added to `feat/integrated-platform-tools`. Run #138 passed before this feature. No physical-device test or Windows DPI matrix test is claimed.

## Latest verified build

- GitHub Actions run: [#138 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52356444594)
- Verified commit: `2d43827d614f5e9d49f234b423dbc506412c53f2`
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET 10 restore: passed
- WPF Release build: passed
- xUnit unit tests: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact ID: `18076506088` (`AETHER-TOOL-Windows-x64-preview`, expires 2027-01-11)
- Artifact archive digest: `sha256:a58c700a30181894b7bf7d280e8bddb50cdcdf1b26a29f0b908409ac946e64ac`

The artifact includes the self-contained Windows x64 EXE and generated SHA-256 file. CI validates compilation and packaging, not physical-device compatibility.

## Device probe issue found from user screenshot

The preview package does not include ADB/Fastboot executables and the manifest hashes are intentionally empty. Therefore the resolver rejects both tools before process launch. Earlier UI logic represented unavailable tool results as numeric zero and logged a misleading "enumeration completed" message. This is not evidence of a USB/driver/device fault.

The source now represents unexecuted probe counts as unknown, reports tool-unavailable states accurately, and distinguishes partial scans from completed scans. The current probe service uses injectable tool/process interfaces, handles ADB and Fastboot failures independently, and distinguishes ADB `unauthorized` and `offline` rows from an empty device list. A failed ADB launch no longer prevents the Fastboot probe from running.

Run #75 validates the device-probe behavior. Run #81 adds and validates the user-supplied tool staging workflow. The application first checks the managed user-data manifest, then the bundled manifest; each executable must pass SHA-256 validation before launch. A user can now stage a pinned package from the Tencent Cloud mirror or import a local package. The public preview still does not bundle ADB / Fastboot, and no physical device is available for compatibility validation.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.
- Six distinct workspace content surfaces; navigation now switches the displayed content instead of only changing the heading.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing uses read-only `adb -P <isolated-loopback-port> devices -l` and `fastboot devices`; ADB mDNS discovery is disabled for AETHER-launched probes and that temporary server is explicitly stopped.
- Process execution with discrete argument tokens, redirected output, timeout handling and process-tree termination.
- Tool resolution restricted to paths inside the application directory and an explicit manifest.
- SHA-256 verification before a host utility is allowed to run.
- Local activity entries for probe start and completion.
- Strict ADB/Fastboot output parsers with xUnit coverage for authorized/offline/unauthorized rows and noisy Fastboot output.
- Independent ADB/Fastboot probe paths with explicit handling for missing tools, process launch failures, non-zero exits, timeouts and partial results.
- Four DeviceProbeService tests covering missing tools, authorized ADB devices, unauthorized ADB state and continuation of Fastboot scanning after ADB launch failure.
- ToolResolver hardened for malformed manifest data, absolute paths, path traversal, empty/invalid hashes and hash mismatch; an injectable base directory supports isolated tests.
- Eight ToolResolver xUnit cases covering empty/invalid/mismatched/matching hashes, outside-root paths, malformed JSON, wrong JSON value types and unknown tool IDs.
- Windows x64 self-contained single-file build workflow.
- Optional local Platform-Tools import from Settings: requires adb.exe and fastboot.exe in the same user-selected directory, stages only those executables, adjacent DLLs (excluding WINUSB.DLL), NOTICE / LICENSE and source.properties into `%LOCALAPPDATA%\AETHER TOOL`, and writes a content-fingerprinted SHA-256 manifest.
- Composite tool resolution prefers the user-staged package and then checks the application-bundled package.
- Windows USB discovery reads present PnP nodes and driver state, then identifies ADB, Fastboot and Qualcomm 9008 interfaces without installing or changing drivers.
- Home, Device, Fastboot, EDL, Backup & History and Settings each show their own workspace. Device enumeration and QDL list are read-only.
- Backup & History lets the user choose a local directory, save aggregate diagnostic reports and review saved reports. Reports omit device instance IDs and raw probe details; the app does not copy or restore personal files.
- Settings can download pinned Platform-Tools 37.0.3 through the Tencent Cloud mainland mirror or import a local directory / ZIP; both paths use secure staging and executable SHA-256 checks.

## Deliberately not implemented

- ADB/Fastboot/QDL vendor binaries are not included in this repository preview. The ADB/Fastboot manifest hashes are empty, which deliberately blocks execution.
- QDL is limited to the read-only list operation. No Firehose programmer/device profiles are bundled, and no hardware compatibility has been verified.
- No Firehose programmer/device profiles are bundled.
- No partition reads or writes, flashing, erasing, booting, rebooting, GPT editing or XML execution is exposed.
- No driver installation is performed by the application.
- No physical-device tests, Windows DPI matrix tests or runtime UI tests are claimed.

## Next validation gates

Parser, DeviceProbeService and ToolResolver unit tests are part of the Windows CI gate. They validate parsing, not-run/partial probe states, independent tool failures, manifest/hash/path validation, local package staging, filtering of unrelated executables and re-resolution of staged binaries. They do not yet launch real ADB/Fastboot binaries or test a real USB device. Run #75 verified these source changes, as well as the prior six-workspace navigation and PDB-free publish configuration.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Complete the pinned Windows Platform-Tools archive, dependency and per-component license audit before deciding whether to bundle any binaries.
4. Validate the new local staging workflow on a clean Windows machine with a user-obtained official Platform-Tools folder; confirm real `adb devices -l` and `fastboot devices` output with physical devices.
5. Test the Windows PnP scan and imported ADB/Fastboot tools against physical devices; no compatible device was available during this implementation.
6. Keep all device-changing actions unavailable until a separately reviewed and tested backend and device profile set exist.
