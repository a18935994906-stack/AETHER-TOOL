# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Latest verified build

- GitHub Actions run: [#44 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52189748916)
- Verified commit: `fc735256199a4bc918e4344a559ddcc43a5e3ec6`
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET 10 restore: passed
- WPF Release build: passed
- xUnit unit tests: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact ID: `18007781656` (`AETHER-TOOL-Windows-x64-preview`)
- Artifact archive digest: `sha256:0272d9988c0dbffeadfb5eb9e9ef18fb82ae309b14c3df6968dc3e66ea68fde0`
- Published EXE SHA-256: `280120cb0d657f90e9c45783cbba0c0e377a57716138916bc8896223df520b23`

The artifact was downloaded and inspected. It contains a Windows x64 PE32+ GUI executable and its checksum file; the checksum verification passed. This artifact predates the latest workspace-view changes described below. CI success validates compilation and packaging only, not physical-device compatibility.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.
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

The parser unit tests are part of the Windows CI gate. The current suite covers output classification only; it does not yet test real USB devices or tool execution. A source audit now also checks that each navigation entry has a dedicated content trigger and that the preview publish excludes PDB debug symbols; the new checks await the next CI run.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Add an approved, redistributable Android Platform-Tools package and regenerate its manifest hashes.
4. Extend unit tests for tool manifest validation and process-runner edge cases.
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
