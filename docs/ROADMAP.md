# AETHER TOOL — Roadmap

## Stage 1 — Buildable application shell
- Stabilize the .NET 10 / WPF solution.
- Verify CI compilation and single-file packaging.
- Validate startup, layout and DPI behavior on Windows.
- Keep unsupported actions visibly disabled or marked as not implemented.

## Stage 2 — Device information and diagnostics
- Add robust parsing and presentation of ADB device states.
- Add driver and host-environment diagnostics without installing drivers.
- Add device profile metadata and connection history.
- Add structured, exportable diagnostic logs.

## Stage 3 — Backup catalog
- Build a local backup index with file size, timestamp and SHA-256.
- Verify existing backup files without modifying the connected device.
- Record provenance and the tool/profile version used.

## Stage 4 — Protocol workspace refinement
- Complete Fastboot read-only environment and capability reporting.
- Define an EDL device/profile model and validate programmer metadata.
- Do not present an EDL/Firehose workflow as functional until its host backend, device profiles and validation are separately tested.

## Release gates
- Windows x64 CI succeeds.
- Startup and UI scaling are checked at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
- No unverified or un-hash-verified executable can be launched.
- User-visible documentation matches the actual implemented capability.
