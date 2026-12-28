# AETHER TOOL — Engineering Status

## Current source line

The repository contains a .NET 10 / WPF x64 preview application with six-workspace navigation, an asynchronous read-only device probe workflow, structured activity entries and a verified-tool resolver.

## Latest verified build

- GitHub Actions run: [#75 — success](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52195372401)
- Verified commit: `f1a20390ce292f3982f5ade939a57648d769d8ad`
- Windows runner: `windows-latest`
- Static source audit: passed
- .NET 10 restore: passed
- WPF Release build: passed
- xUnit unit tests: passed
- Self-contained single-file publish: passed
- SHA-256 generation: passed
- Artifact upload: passed
- Artifact ID: `18011465011` (`AETHER-TOOL-Windows-x64-preview`)
- Artifact archive digest: `sha256:212318d1df82e4836554facb6018d754757ced637e9ae22d7789666a8e5ba251`
- Published EXE SHA-256: `bef99b906c305a5ff563eded8aeeefaa5f20f5eaa1b4c4479b55bd0baa541e5c`

The downloaded artifact was inspected. Its ZIP digest matches the GitHub artifact digest, and the EXE SHA-256 matches the included `SHA256SUMS.txt`. The EXE is a PE32+ Windows x64 GUI executable. The archive contains only the EXE, tool manifest and checksum file; no PDB debug-symbol file is included. CI validates compilation and packaging, not physical-device compatibility.

## Device probe issue found from user screenshot

The preview package does not include ADB/Fastboot executables and the manifest hashes are intentionally empty. Therefore the resolver rejects both tools before process launch. Earlier UI logic represented unavailable tool results as numeric zero and logged a misleading "enumeration completed" message. This is not evidence of a USB/driver/device fault.

The source now represents unexecuted probe counts as unknown, reports tool-unavailable states accurately, and distinguishes partial scans from completed scans. The current probe service uses injectable tool/process interfaces, handles ADB and Fastboot failures independently, and distinguishes ADB `unauthorized` and `offline` rows from an empty device list. A failed ADB launch no longer prevents the Fastboot probe from running.

Run #75 validates these source changes and the new service-level tests. Even with these improvements, the preview still cannot enumerate physical devices because ADB/Fastboot binaries are not yet packaged.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.\n- Six distinct workspace content surfaces; navigation now switches the displayed content instead of only changing the heading.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing through the exact read-only commands `adb devices -l` and `fastboot devices`.
- Process execution with discrete argument tokens, redirected output, timeout handling and process-tree termination.
- Tool resolution restricted to paths inside the application directory and an explicit manifest.
- SHA-256 verification before a host utility is allowed to run.
- Local activity entries for probe start and completion.
- Strict ADB/Fastboot output parsers with xUnit coverage for authorized/offline/unauthorized rows and noisy Fastboot output.\n- Independent ADB/Fastboot probe paths with explicit handling for missing tools, process launch failures, non-zero exits, timeouts and partial results.\n- Four DeviceProbeService tests covering missing tools, authorized ADB devices, unauthorized ADB state and continuation of Fastboot scanning after ADB launch failure.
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

Parser, DeviceProbeService and ToolResolver unit tests are part of the Windows CI gate. They validate parsing, not-run/partial probe states, independent tool failures, and manifest/hash/path validation. They do not yet launch real ADB/Fastboot binaries or test a real USB device. Run #75 verified these source changes, as well as the prior six-workspace navigation and PDB-free publish configuration.

1. Run the EXE on a clean Windows x64 machine and inspect first-launch behavior.
2. Validate layout at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
3. Add an approved, redistributable Android Platform-Tools package and regenerate its manifest hashes.
4. Extend unit tests for tool manifest validation and process-runner edge cases.
5. Add read-only device detail and durable backup catalog workflows.
6. Keep EDL and device-specific programmer support visibly unavailable until a separately tested backend and profile set exist.
