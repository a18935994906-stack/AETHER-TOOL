# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Latest verified build

- GitHub Actions run: [#52 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52190352653)
- Verified commit: `a335e33e70b67ff444eb7a4ce45c4df750e38e18`
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET 10 restore: passed
- WPF Release build: passed
- xUnit unit tests: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact ID: `18007844165` (`AETHER-TOOL-Windows-x64-preview`)
- Artifact archive digest: `sha256:d223ffd48dfed4c300cbcd1ad467e9c0506a0dd9aec8eab34fa13f842a1c0314`
- Published EXE SHA-256: `0a8ac67929464494b9eab733fbb13801c81c41110567038b82f7b6176175f3a5`

The artifact was downloaded and inspected. It contains only the Windows x64 GUI executable, tool manifest and checksum file; no PDB debug-symbol file is included. Both the EXE checksum and downloaded ZIP digest match their recorded SHA-256 values. CI success validates compilation and packaging only, not physical-device compatibility.

## Device probe issue found from user screenshot

The preview package does not include ADB/Fastboot executables and the manifest hashes are intentionally empty. Therefore the resolver rejects both tools before process launch. Earlier UI logic represented unavailable tool results as numeric zero and logged a misleading "enumeration completed" message. This is not evidence of a USB/driver/device fault.

The current source represents unexecuted probe counts as unknown, reports that scanning was not executed when tools are unavailable, and distinguishes partial scans from completed scans. Run #58 validated the first correction; Run #60 also validated the ToolResolver hardening and tests. Even with the truthful status correction, the preview still cannot enumerate physical devices because ADB/Fastboot binaries are not yet packaged.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.\n- Six distinct workspace content surfaces; navigation now switches the displayed content instead of only changing the heading.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing through the exact read-only commands `adb devices -l` and `fastboot devices`.
- Process execution with discrete argument tokens, redirected output, timeout handling and process-tree termination.
- Tool resolution restricted to paths inside the application directory and an explicit manifest.
- SHA-256 verification before a host utility is allowed to run.
- Local activity entries for probe start and completion.
- Strict ADB/Fastboot output parsers with xUnit coverage for authorized/offline/unauthorized rows and noisy Fastboot output.
- ToolResolver hardened for malformed manifest data, absolute paths, path traversal, empty/invalid hashes and hash mismatch; an injectable base directory supports isolated tests.
- Eight ToolResolver xUnit cases covering empty/invalid/mismatched/matching hashes, outside-root paths, malformed JSON, wrong JSON value types and unknown tool IDs.
- Windows x64 self-contained single-file build workflow.

## Deliberately not implemented

- ADB/Fastboot/QDL vendor binaries are not included in this repository preview. The ADB/Fastboot manifest hashes are empty, which deliberately blocks execution.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
- No Firehose programmer/device profiles are bundled.
- No partition reads or writes, flashing, erasing, booting, rebooting, GPT editing or XML execution is exposed.
- No driver installation is performed by the application.
- No physical-device tests, Windows DPI matrix tests or runtime UI tests are claimed.

## Next validation gates

The parser and ToolResolver unit tests are part of the Windows CI gate. They cover text classification and tool-manifest/hash/path validation, but do not yet test a real USB device or launch the real ADB/Fastboot binaries. Run #52 also verified the six workspace content triggers and the PDB-free publish configuration.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Add an approved, redistributable Android Platform-Tools package and regenerate its manifest hashes.
4. Extend unit tests for tool manifest validation and process-runner edge cases.
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
