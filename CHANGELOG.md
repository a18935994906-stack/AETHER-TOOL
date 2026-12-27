# Changelog

## v0.3.0 — Windows x64 Preview

### Post-Run #44 source updates — verified by Run #52

- Added distinct content views for all six workspaces; selecting a workspace now switches the main content surface.
- Added source-audit checks for all six content triggers.
- Updated the Windows preview publish command to exclude PDB debug symbols.
- Added a source-audit check for the clean preview publish settings.
- Verified by [GitHub Actions Run #52](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52190352653): source audit, Restore, WPF Build, xUnit tests, publish, checksum generation and Artifact upload all succeeded.


- Replaced the static-only starter screen with a WPF workspace dashboard.
- Added six workspace navigation entries.
- Added MVVM observable state and asynchronous command helpers.
- Added read-only ADB and Fastboot device enumeration flow.
- Added safe process execution with explicit argument tokens, timeout and cancellation handling.
- Added application-local tool manifest lookup and SHA-256 verification.
- Added a Windows x64 GitHub Actions workflow for restore, build, self-contained single-file publish, checksum generation and artifact upload.
- Verified CI run #52 completed successfully.

### Known limitations

- ADB/Fastboot binaries are not bundled; manifest hashes remain empty.
- Qualcomm EDL / 9008 backend is not connected.
- Device-changing operations are not implemented.
- Physical-device and DPI validation remain outstanding.
