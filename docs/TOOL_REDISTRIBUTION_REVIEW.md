# ADB / Fastboot redistribution review

Review date: 2026-12-28  
Scope: Windows x64 host tools required for read-only device enumeration in AETHER TOOL.

## Current decision

Do not copy the entire Android SDK or Platform-Tools archive into the application. The current preview continues to omit ADB/Fastboot binaries and keeps their manifest hashes empty. A packaged-tool pipeline is a viable candidate, but it must extract and audit only the required host executables and runtime dependencies and must carry all applicable license notices.

This document records a technical license review, not legal advice.

## Official source facts

- Android SDK Platform-Tools is the official package containing ADB and Fastboot. The official release notes currently list Platform-Tools 37.0.1 (July 2026). Its Windows ADB notes describe the newer `libadbusb` USB backend.  
  Source: https://developer.android.com/tools/releases/platform-tools
- The Android SDK license clause 3.4 restricts redistribution of the SDK as a whole, while clause 3.5 states that components licensed under open-source software licenses are governed by their own open-source licenses. The exact license and notices for each extracted component must therefore be reviewed independently.  
  Source: https://developer.android.com/tools/releases/platform-tools
- AOSP describes Apache 2.0 as the preferred license for most, but not necessarily all, Android source code. Do not assume every dependency is Apache 2.0.  
  Source: https://source.android.com/license
- The Platform-Tools NOTICE lists `/bin/adb` under Apache License 2.0.  
  Source: https://chromium.googlesource.com/android_tools/+/HEAD/sdk/platform-tools/NOTICE.txt
- The AOSP Fastboot build metadata identifies both Apache-2.0 and BSD licensing for the fastboot package.  
  Source: https://android.googlesource.com/platform/system/core/+/refs/heads/main/fastboot/Android.bp
- The Windows ADB USB API source carries an Apache 2.0 notice, and the AOSP Windows build metadata identifies the `AdbWinApi.dll` and `AdbWinUsbApi.dll` prebuilt components. Their exact packaged binary notices and dependencies must still be checked against the pinned archive.  
  Sources: https://android.googlesource.com/platform/development/+/master/host/windows/usb/winusb/AdbWinUsbApi.cpp and https://android.googlesource.com/platform/development/+/master/host/windows/Android.bp

## Proposed Windows tool payload

Candidate files only; final file list depends on dependency inspection of the pinned Windows archive:

- `adb.exe`
- `fastboot.exe`
- `AdbWinApi.dll`
- `AdbWinUsbApi.dll`
- Any additional runtime DLL proven necessary by import inspection
- `source.properties`
- The complete original `NOTICE.txt`, plus any additional license texts required by components not covered by that notice

Do not include unrelated SDK utilities such as filesystem tools, emulator tools or build tools.

## Required release gate

1. Pin one exact Platform-Tools version and the exact official Windows archive URL.
2. Verify the archive against official repository metadata and an independently recorded SHA-256 before extraction.
3. Extract the minimum file set; inspect PE imports to identify every required runtime DLL.
4. Map each shipped binary and DLL to its upstream source component and license.
5. Include required license and NOTICE texts in the application package and make them accessible from Settings / About.
6. Generate the application tool manifest from the actual staged file bytes; every shipped tool must have a non-empty SHA-256.
7. Add CI checks for the pinned version, expected file set, license files and generated hashes.
8. Test `adb devices -l` and `fastboot devices` on Windows with a real device in the relevant modes. A successful build or a fake tool test is not hardware validation.

## Current blockers

- The exact Windows archive has not yet been fetched and inspected in the AETHER TOOL build pipeline; the local attempt to fetch it from this environment failed, so the file list and digest remain unverified here. A third-party package-manager hash is not accepted as official provenance.
- DLL dependency closure and every shipped binary's licensing obligations have not yet been fully recorded.
- No ADB or Fastboot binary is currently bundled. Device scanning therefore remains unavailable in the preview.
- No physical Windows device test has been completed.
