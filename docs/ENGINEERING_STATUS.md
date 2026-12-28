# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Offline-only import refactor under review (not yet verified)

PR #1 is being revised after review of the product's trust boundary. The earlier direct-Google download experiment is being removed. The branch now aims to support only explicit user-selected local ZIP and directory imports.

- No HTTP client, socket, DNS, telemetry, account, key-validation or auto-update feature is intended in the Community EXE.
- ZIP import is constrained to the `platform-tools/` root, bounded by archive size, entry count and expanded size, and rejects traversal, duplicate names and links/reparse points.
- Selected local payload files are staged through the existing SHA-256 package manager.
- The generated SHA-256 values prove the staged files have not changed since import; they do not authenticate the original download source.
- The static source audit is being extended to reject common application networking APIs and unreviewed app NuGet dependencies.

**Status:** implementation is on `feat/integrated-platform-tools`; Windows CI for the revised branch has not yet been confirmed. Do not treat these changes as a verified release until CI passes.

## Latest verified build

- GitHub Actions run: [#81 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52196410401)
- Verified commit: `cdfc1c04953af2811b6174e4b707270c5fc0ed9b`
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET 10 restore: passed
- WPF Release build: passed
- xUnit unit tests: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact ID: `18011115468` (`AETHER-TOOL-Windows-x64-preview`)
- Artifact archive digest: `sha256:50cfd323c99c17e117c747df34cdfbc265379cd67c3a479f697f02b2e8e0a1a6`
- Published EXE SHA-256: `e512b60ff73d95e49892bb4a5ec51c106bde0cd3903fa7d82bb1392d09bee1e3`

The downloaded artifact was inspected. Its ZIP digest matches the GitHub artifact digest, and the EXE SHA-256 matches the included `SHA256SUMS.txt`. The EXE is a PE32+ Windows x64 GUI executable. The archive contains only the EXE, tool manifest and checksum file; no PDB debug-symbol file is included. CI validates compilation and packaging, not physical-device compatibility.

## Device probe issue found from user screenshot

The preview package does not include ADB/Fastboot executables and the manifest hashes are intentionally empty. Therefore the resolver rejects both tools before process launch. Earlier UI logic represented unavailable tool results as numeric zero and logged a misleading "enumeration completed" message. This is not evidence of a USB/driver/device fault.

The source now represents unexecuted probe counts as unknown, reports tool-unavailable states accurately, and distinguishes partial scans from completed scans. The current probe service uses injectable tool/process interfaces, handles ADB and Fastboot failures independently, and distinguishes ADB `unauthorized` and `offline` rows from an empty device list. A failed ADB launch no longer prevents the Fastboot probe from running.

Run #75 validates the device-probe behavior. Run #81 adds and validates the interim user-supplied tool staging workflow. The application first checks the managed user-data manifest, then the bundled manifest; each executable must pass SHA-256 validation before launch. The staging action does not download tools, bundle them into the public preview, or independently prove their provenance. Even with this entry point, the preview cannot enumerate a physical device until the user imports a valid tool folder or a separately approved package is shipped.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.
- Six distinct workspace content surfaces; navigation now switches the displayed content instead of only changing the heading.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing through the exact read-only commands `adb devices -l` and `fastboot devices`.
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

## Deliberately not implemented

- ADB/Fastboot/QDL vendor binaries are not included in this repository preview. The ADB/Fastboot manifest hashes are empty, which deliberately blocks execution.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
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
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
