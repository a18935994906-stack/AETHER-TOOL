# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Verified build

- GitHub Actions run: [#30 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52152037633)
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET restore: passed
- WPF build: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact: `AETHER-TOOL-Windows-x64-preview`

The generated EXE is a Windows x64 PE32+ GUI executable. Build success proves compilation and packaging only; it does not prove device compatibility.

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

The parser unit tests are now part of the Windows CI gate. The current test suite covers output classification only; it does not yet test real USB devices or tool execution.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Add an approved, redistributable Android Platform-Tools package and regenerate its manifest hashes.
4. Add unit tests for ADB/Fastboot output parsing and manifest validation.
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
