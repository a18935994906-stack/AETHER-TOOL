# ADB / Fastboot redistribution review

Review date: 2026-12-28  
Scope: Windows x64 host tools required for read-only device enumeration in AETHER TOOL.

## Current decision

Do not redistribute the complete Android SDK or copy the entire Platform-Tools archive blindly into AETHER TOOL. A minimal, pinned Platform-Tools payload may be technically feasible, but each executable, DLL and statically linked dependency must be mapped to its upstream component and applicable license before packaging. This is a technical engineering review, not legal advice.

The Community application does not bundle or re-host Platform-Tools. It now offers a user-triggered download of the exact stable Windows 37.0.3 archive from the Tencent Cloud mainland mirror. The user must accept the Android SDK license in Settings first. The app pins the mirror URL, archive size and SHA-256, rejects redirects and stages only after the complete archive hash matches. Local ZIP and extracted-directory imports remain available. This technical review confirms byte identity with the recorded upstream package hash; it does not determine whether Tencent's mirror has separate authorization to serve the package.

No ADB or Fastboot binaries are currently included in the preview. Their manifest hashes remain empty, so the application correctly reports that device scanning cannot run.

## Official source facts

- The official Platform-Tools release notes list **37.0.3 (November 2026)** as the latest stable revision. **37.0.4 (December 2026)** is explicitly marked Canary and is not the default candidate for a normal-user release. The release page explains that its generic download links always point to the most recent version, so a reproducible build must pin and verify an exact archive rather than silently following that moving link.  
  Source: https://developer.android.com/tools/releases/platform-tools
- The same release notes state that Platform-Tools contains ADB and Fastboot. Windows-specific changes recorded for 37.0.1 include lazy loading of `wlanapi.dll` and introduction of `libadbusb` to replace the older libusb backend. These release notes do not prove the exact DLL set required by a particular archived Windows build; inspect the pinned binaries themselves.  
  Source: https://developer.android.com/tools/releases/platform-tools
- The current Android SDK license terms state in section 3.4 that copying or redistributing the SDK or any part is restricted except where applicable third-party licenses require otherwise. Section 3.5 says open-source-licensed SDK components are governed by their own open-source licenses. This requires component-by-component analysis; it is not a blanket permission to redistribute the entire package.  
  Source: https://developer.android.com/studio/terms
- The Platform-Tools NOTICE includes an ADB section under Apache License 2.0. The NOTICE also contains many other component notices, including a separate libwinpthread license block. The ADB binary's full Windows dependency and notice closure must be identified; the ADB section alone must not be assumed to cover every bundled dependency.  
  Source: https://chromium.googlesource.com/android_tools/+/refs/heads/main/sdk/platform-tools/NOTICE.txt
- AOSP Fastboot build metadata declares Apache-2.0 and BSD license kinds for the fastboot package. The package has multiple platform dependencies, so source-level license declarations and the actual Windows binary dependency closure both need review.  
  Source: https://android.googlesource.com/platform/system/core/+/refs/heads/main/fastboot/Android.bp
- AOSP Windows ADB USB source files carry Apache-2.0 headers. The AOSP AdbWinApi implementation dynamically loads AdbWinUsbApi.dll from the same directory when the Windows system component WINUSB.DLL is present. WINUSB.DLL is a Windows system component and is not a file to copy into the application. This source-level behavior is a clue for dependency inspection, not proof of the exact files in the pinned release archive.  
  Sources: https://android.googlesource.com/platform/development/+/master/host/windows/usb/api/AdbWinApi.cpp and https://android.googlesource.com/platform/development/+/master/host/windows/usb/winusb/AdbWinUsbApi.cpp

## Interim local staging path

A pinned Platform-Tools ZIP downloaded from the Tencent Cloud mirror or a user-selected local ZIP / extracted folder can be imported into `%LOCALAPPDATA%\\AETHER TOOL` for local validation. The application copies only `adb.exe`, `fastboot.exe`, adjacent DLLs (excluding `WINUSB.DLL`), `NOTICE` / `LICENSE` files and `source.properties`. It records a source version if supplied and generates SHA-256 values from the copied bytes.

ZIP import is restricted to files directly under the `platform-tools/` root. It rejects path traversal, duplicate names, symbolic links / reparse points, excessive entry counts and oversized archives or expanded content. Unneeded executables are not extracted.

This is a local staging workflow, not a redistributed tool bundle. The downloaded archive is checked against a pinned package SHA-256 before import; local user-selected archives do not have the same archive-level provenance check. Per-file hashes protect staged bytes against later modification. This path permits device testing while the public-bundle redistribution review remains open.

## Proposed Windows payload

Candidate files, subject to inspection of one pinned official Windows archive:

- `adb.exe`
- `fastboot.exe`
- `AdbWinApi.dll` and `AdbWinUsbApi.dll`, only if required by the selected ADB build
- Any additional non-system runtime DLL proven necessary by import and runtime-dependency inspection
- `source.properties` or equivalent version metadata
- The applicable original NOTICE and license texts for every shipped component and bundled dependency

Do not include unrelated SDK utilities. Do not package Windows system DLLs such as WINUSB.DLL.

## Required release gate

1. Pin the exact stable Platform-Tools version, official upstream package identity and the Tencent Cloud mirror URL. Do not use the moving “latest” download endpoint.
2. Obtain the archive and verify its digest against trustworthy upstream metadata or an independently reproducible source. Record the exact bytes and provenance in CI.
3. Inspect PE imports and runtime loading behavior for adb.exe, fastboot.exe and every proposed DLL. Review static linking as well as dynamic imports.
4. Map every shipped executable, DLL and linked dependency to source component, license type, required notice and redistribution obligations.
5. Include all applicable notices and license texts in the application package and expose them from Settings / About.
6. Generate the application manifest from the staged bytes. Every executable and DLL must have a non-empty SHA-256.
7. Add CI checks for the pinned version, expected file set, license inventory and generated hashes.
8. Test real Windows ADB and Fastboot enumeration with physical devices in the relevant modes. A successful build or a fake process test is not hardware validation.

## Current blockers

- The exact pinned Windows archive was downloaded from the Tencent Cloud mirror and its SHA-256 matched the recorded 37.0.3 Windows package hash. The archive file list and full native dependency closure still need review before any binary can be bundled.
- The full dependency closure for the actual Windows binaries and every redistribution obligation have not yet been recorded.
- No ADB or Fastboot binary is bundled; device scanning remains unavailable until the user completes the verified download or imports a local package.
- No physical Windows device test has been completed.
