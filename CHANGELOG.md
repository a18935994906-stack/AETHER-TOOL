# Changelog

## v0.3.0 — Windows x64 Preview

### Domestic Platform-Tools download

- Added an explicit Settings action to download pinned Windows Platform-Tools 37.0.3 from the Tencent Cloud mainland mirror.
- Required acceptance of the Android SDK license before enabling the download action.
- Pinned the archive URL, byte length and SHA-256; rejected redirects, incomplete downloads and checksum mismatches before ZIP import.
- Kept the downloaded archive temporary and deleted it after import or failure.
- Updated the source audit, network policy, redistribution review and user-facing documentation to describe the single allowed download path.
- Verified the feature build in [GitHub Actions Run #142](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52554830158): source audit, .NET 10 build, all 45 tests, publish and artifact upload passed.
- Preview artifact ID: `18158817012`; ZIP SHA-256: `ce915ce846559a9e73ac14b36844c33bd721eb43dcd260b056b431ef348c8309`.

### Run #81 — local Platform-Tools staging

- Added a Settings action that lets the user select adb.exe from a local Platform-Tools folder; fastboot.exe must be in the same folder.
- Added ToolPackageManager to stage adb.exe, fastboot.exe, adjacent DLLs (excluding the Windows system WINUSB.DLL), NOTICE / LICENSE files and source.properties into the local application data directory.
- Added content fingerprinting, per-file SHA-256 manifest generation and atomic manifest replacement.
- Added CompositeToolResolver: user-staged tools are checked first, followed by any application-bundled tools.
- Added ToolPackageManager tests for staging allow-list, hash generation, missing fastboot rejection and deterministic import.
- Verified source audit, Restore, WPF Build, xUnit tests, publish, SHA-256 and Artifact upload in [Run #81](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52196410401).
- Artifact ZIP SHA-256: `50cfd323c99c17e117c747df34cdfbc265379cd67c3a479f697f02b2e8e0a1a6`.
- EXE SHA-256: `e512b60ff73d95e49892bb4a5ec51c106bde0cd3903fa7d82bb1392d09bee1e3`.


### Run #76 — documentation-synchronized validation

- Rebuilt the documentation-synchronized source line on Windows x64.
- Verified source audit, Restore, WPF Build, xUnit tests, self-contained publish, SHA-256 generation and Artifact upload.
- Artifact ZIP SHA-256: `f111923935d262f7be6ea6745ac1f37cc188ab539182dfb582f2a9867059ec2f`.
- EXE SHA-256: `b61fe0295b065ceec6b7cc6ef038551d0cde3ccd445222344b4bc6458ef22320`.

### Run #75 — verified probe diagnostics

- Added injectable interfaces for tool resolution and process execution.
- Reworked ADB and Fastboot probing so each tool reports missing, launch-failed, timed-out, non-zero-exit and completed states independently.
- ADB status now differentiates authorized, unauthorized and offline device rows.
- A Fastboot probe continues even if ADB fails to start.
- Added four DeviceProbeService tests; parser and ToolResolver tests remain in the CI gate.
- Corrected diagnostic logging so a missing/unlaunchable tool cannot masquerade as a zero-device scan.
- Verified all changes in [GitHub Actions Run #75](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52195372401).
- Artifact ZIP SHA-256: `212318d1df82e4836554facb6018d754757ced637e9ae22d7789666a8e5ba251`.
- EXE SHA-256: `bef99b906c305a5ff563eded8aeeefaa5f20f5eaa1b4c4479b55bd0baa541e5c`.


### Run #58–#60 verified updates

- Fixed misleading device enumeration results: unavailable tools now produce an unknown/not-scanned state instead of a false numeric zero.
- Added explicit logs for not-run, partial and completed device scans.
- Hardened ToolResolver against malformed JSON fields, rooted paths, traversal paths, malformed hashes and hash mismatch.
- Added eight ToolResolver unit tests and made its application base directory injectable for isolated tests.
- Verified all updates in [GitHub Actions Run #60](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52193171481).
- Verified Artifact ZIP SHA-256: `d223ffd48dfed4c300cbcd1ad467e9c0506a0dd9aec8eab34fa13f842a1c0314`.
- Verified EXE SHA-256: `0a8ac67929464494b9eab733fbb13801c81c41110567038b82f7b6176175f3a5`.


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
