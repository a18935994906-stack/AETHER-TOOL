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
- Artifact ID: `18007747226` (`AETHER-TOOL-Windows-x64-preview`)
- Artifact archive digest: `sha256:461e79480c78a59d11055963723bf4f0b0bdb0e0f8d072ef18dd0aba29115f19`
- Published EXE SHA-256: `67187d461a4ce09ea87288eaa185de239cae5cb62cb8ed3f3a928e2d506024db`

The artifact was downloaded and inspected. It contains only the Windows x64 PE32+ GUI executable, tool manifest and checksum file; no PDB debug-symbol file is included. Both the EXE checksum and the downloaded ZIP digest match their recorded SHA-256 values. CI success validates compilation and packaging only, not physical-device compatibility.

## Device probe issue found from user screenshot

The preview package does not include ADB/Fastboot executables and the manifest hashes are intentionally empty. Therefore the resolver rejects both tools before process launch. Earlier UI logic represented unavailable tool results as numeric zero and logged a misleading "enumeration completed" message. This is not evidence of a USB/driver/device fault.

The current source now represents unexecuted probe counts as unknown, reports "scan not executed" when neither tool is available, and distinguishes partial scans from completed scans. The static audit checks this behavior. These corrections require a fresh Windows CI run before being called build-verified.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.\n- Six distinct workspace content surfaces; navigation now switches the displayed content instead of only changing the heading.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing through the exact read-only commands `adb devices -l` and `fastboot devices`.
- Process execution with discrete argument tokens, redirected output, timeout handling and process-tree termination.
- Tool resolution restricted to paths inside the application directory and an explicit manifest.
- SHA-256 verification before a host utility is allowed to run.
- Local activity entries for probe start and completion.
- Strict ADB/Fastboot output parsers with an xUnit test project covering authorized/offline/unauthorized rows and noisy Fastboot output.
- Windows x64 self-contained single-file build workflow.

## Deliberately not implemented

- ADB/Fastboot/QDL vendor binaries are not included in this repository preview. The ADB/Fastboot manifest hashes are empty, which deliberately blocks execution.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
- No Firehose programmer/device profiles are bundled.
- No partition reads or writes, flashing, erasing, booting, rebooting, GPT editing or XML execution is exposed.
- No driver installation is performed by the application.
- No physical-device tests, Windows DPI matrix tests or runtime UI tests are claimed.

## Next validation gates

The parser unit tests are part of the Windows CI gate. The current suite covers output classification only; it does not yet test real USB devices or tool execution. Run #52 also verified the six workspace content triggers and the PDB-free publish configuration.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Add an approved, redistributable Android Platform-Tools package and regenerate its manifest hashes.
4. Extend unit tests for tool manifest validation and process-runner edge cases.
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
