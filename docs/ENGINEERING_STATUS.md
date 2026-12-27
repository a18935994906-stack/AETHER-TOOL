# AETHER TOOL — Engineering Status

## Current source line

The repository currently contains a .NET 10 / WPF x64 preview application with a six-workspace navigation shell, an asynchronous read-only device probe workflow, structured activity entries, and a verified-tool resolver.

## Implemented in this preview

- WPF window shell and six workspace navigation entries.
- Dark graphite / cool-blue UI foundation.
- MVVM property notification and asynchronous command helper.
- ADB/Fastboot probing through the exact read-only commands `adb devices -l` and `fastboot devices`.
- Process execution with discrete argument tokens, redirected output, timeout handling and process-tree termination.
- Tool resolution restricted to paths in the application directory and an explicit tool manifest.
- SHA-256 verification before a host utility is allowed to run.
- Local activity log entries for probe start and completion.
- Windows x64 self-contained single-file preview build workflow.

## Deliberately not implemented

- ADB/Fastboot/QDL vendor binaries are not included in this repository preview.
- Empty manifest hashes mean the application will not execute placeholder tools.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
- No Firehose programmer/device profiles are bundled.
- No partition reads or writes, flashing, erasing, booting, rebooting, GPT editing, or XML execution is exposed.
- No driver installation is performed by the application.
- No Windows runtime, DPI matrix, or physical-device test is claimed until the Actions build and manual Windows checks are completed.

## Validation

The CI workflow runs the Python source audit, restores and builds the WPF solution on a Windows runner, publishes a self-contained x64 preview, calculates SHA-256, and uploads the result as a short-lived Actions artifact.

A successful CI build proves compilation and packaging only. It does not prove device compatibility or validate any unsupported device workflow.
