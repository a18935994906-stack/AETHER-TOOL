# AETHER TOOL

**Beyond the Bootloader.** Android Device Engineering Suite.

A Windows desktop engineering workbench for Android device maintenance. The project is organized around task-oriented graphical workspaces rather than exposing raw command-line tools.

## Planned workspaces

1. Home overview
2. Device management (ADB)
3. Fastboot / FB
4. Qualcomm EDL / 9008
5. Backup & history
6. Settings

## Current engineering status

The current WPF source preview is an architectural/UI scaffold, not a finished device-maintenance release.

Implemented in the source preview:
- WPF shell and six-workspace navigation
- Dark graphite / cool-blue visual system
- Global task and log panel
- Asynchronous process runner using discrete arguments
- Tool manifest, SHA-256 validation and versioned extraction cache
- Read-only ADB/Fastboot discovery once approved host binaries are staged
- Local image selection and SHA-256 hashing
- Backup index view and release scripts

Not implemented or not verified:
- No compiled Windows EXE is claimed yet
- ADB, Fastboot and QDL binaries are not included in the preview source
- No real Qualcomm 9008 enumeration or EDL client is connected
- No device-specific Firehose programmer profiles are included
- No partition write, flash, erase, boot or XML-flash workflow is exposed
- Real-device and Windows DPI testing remain outstanding

## Build

The intended target is Windows x64 using .NET 10 and WPF. A self-contained single-file preview is intended to be produced by GitHub Actions after the full source tree and workflow are committed. The preview does not bundle vendor tools.

Drivers remain the user's responsibility. Device-specific Firehose programmers must be validated against the exact device profile and must not be treated as universal payloads.

## Safety and scope

AETHER TOOL must clearly identify the connected device, current mode, target and operation summary before any future device-changing workflow. Unverified capabilities must never be presented as implemented.

See `docs/` for architecture, packaging, product principles, validation and next steps.
