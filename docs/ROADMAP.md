# AETHER TOOL — Roadmap

## Stage 1 — Buildable application shell
- Stabilize the .NET 10 / WPF solution.
- Verify CI compilation and single-file packaging.
- Validate startup, layout and DPI behavior on Windows.
- Keep unsupported actions visibly disabled or marked as not implemented.

## Stage 2 — Device information and diagnostics
- ADB/Fastboot read-only status parsing and independent probe handling are implemented.
- Windows USB PnP classification and driver-state diagnostics are implemented without driver installation.
- Physical-device validation and richer device profile metadata remain open.
- Diagnostic reports can be saved locally and reviewed from history.

## Stage 3 — Backup catalog
- Local backup-directory selection and aggregate diagnostic report history are implemented.
- Personal files and device contents are not copied or restored in this stage.
- File-level backup indexing and SHA-256 verification remain future work.

## Stage 4 — Protocol workspace refinement
- Fastboot devices-only probing and QDL list-only probing are implemented.
- No partition, flash, erase, reboot, programmer or profile workflow is exposed.
- Physical-device and device-profile validation remain future work.

## Release gates
- Windows x64 CI succeeds.
- Startup and UI scaling are checked at 800×600, 1280×720, 1920×1080 and common 100%–200% DPI settings.
- No unverified or un-hash-verified executable can be launched.
- User-visible documentation matches the actual implemented capability.
