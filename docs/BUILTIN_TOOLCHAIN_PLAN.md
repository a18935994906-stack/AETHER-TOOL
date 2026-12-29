# AETHER TOOL — Built-in Host Toolchain Plan

Status: embedded-resource runtime and QDL source-build pipeline are in review; CI has not yet verified the resulting payload  
Last reviewed: 2026-12-28

## Product requirement

The Windows x64 Community EXE should ship with its host-side command-line tools embedded as resources. On first launch, AETHER extracts the approved resources into a versioned directory under `%LOCALAPPDATA%\\AETHER TOOL\\runtime\\<toolchain-version>`, verifies each file against a build-generated SHA-256 manifest, and then executes only verified files. No network access, Python installation, PATH configuration or manual tool-directory import should be required for the normal bundled path.

The current ZIP / directory import remains as an optional diagnostic override until the embedded toolchain is proven on physical devices.

## Tool inventory and licensing gates

| Tool | Candidate source | Packaging decision | Remaining gate |
|---|---|---|---|
| ADB | AOSP platform/tools/adb source | Build from source for Windows x64; embed executable and only required runtime DLLs | Resolve all transitive licenses/notices and establish a reproducible Windows build |
| Fastboot | AOSP system/core fastboot source | Build from source for Windows x64; embed executable and only required runtime DLLs | Resolve all transitive licenses/notices and establish a reproducible Windows build |
| Qualcomm EDL host | Qualcomm `qualcomm/qdl` source, BSD-3-Clause | Build Windows x64 from source in CI; bundle qdl.exe and required MinGW runtime DLLs with full license notice | Verify build output, dependency closure, and both supported Windows device backends |
| Firehose programmer | Device / platform-specific vendor payload | Do not ship one universal programmer | Require a verified device profile and explicit authorization for the exact programmer payload |

## Why not blindly copy the official Platform-Tools ZIP?

Google's current SDK agreement distinguishes SDK components under open-source licenses from the broader SDK license. The actual Windows binaries and every dynamically or statically linked dependency must be mapped to their component licenses before redistribution. ADB and Fastboot are open-source AOSP projects, so the preferred route is a reproducible source build with the complete license and NOTICE inventory rather than copying the entire Google SDK ZIP into the product.

Reference: https://developer.android.com/tools/releases/platform-tools

## Qualcomm QDL assessment

The Qualcomm `qualcomm/qdl` repository identifies itself as an EDL/Sahara/Firehose host utility and declares BSD-3-Clause. Its upstream README documents Windows compilation with MSYS2/MinGW and the dependencies libusb, libxml2 and libzip. It documents two Windows backends:
- `qud`: uses the COM interface exposed by the official Qualcomm QDLoader driver.
- `usb`: uses libusb and requires WinUSB binding for the EDL interface.

AETHER should initially bundle the QDL host program and its audited runtime DLL closure, but keep the driver's installation and maintenance with the user. Do not silently replace a user's device driver.

Upstream: https://github.com/qualcomm/qdl

## Implementation progress

- Added an embedded resource resolver that reads a build-generated manifest, validates safe tool IDs and leaf filenames, verifies each resource's SHA-256 while extracting, enforces per-file / total extraction limits, and promotes version-fingerprinted directories under LocalAppData.
- The WPF project embeds the toolchain manifest and any staged payload files into the self-contained EXE.
- Added a deterministic PowerShell staging script. It accepts only the expected tool folders (`adb`, `fastboot`, `qdl`), requires the corresponding executable, hashes every staged file and emits the embedded manifest.
- Added tests for embedded resource extraction and hash validation.
- Added a Windows CI job pinned to Qualcomm QDL `v2.9.1`; it builds from source with the upstream-documented MSYS2 / MinGW64 environment, collects runtime DLLs and license information, then passes the QDL payload to the offline application build.
- Added a QDL discovery service that invokes only `qdl list`. It does not accept programmer files, XML files or any write / erase / flash operation.
- The Firehose programmer remains user-provided and device-specific. AETHER will not ship a universal programmer.

**Not yet complete:** ADB and Fastboot binaries are not staged into the EXE; the QDL CI job and runtime dependency / license inventory have not yet passed verification. The embedded manifest is intentionally empty in source until approved build payloads are produced. A successful WPF build alone does not mean the three tools are bundled.

## Resource layout

Build-time staging (not committed vendor binaries):

```
build-tools/
  adb/
    adb.exe
    AdbWinApi.dll             # only if required by selected build
    AdbWinUsbApi.dll          # only if required by selected build
    LICENSES/
  fastboot/
    fastboot.exe
    runtime DLLs as required
    LICENSES/
  qdl/
    qdl.exe
    runtime DLLs as required
    LICENSE
    THIRD-PARTY-NOTICES/
  toolchain-manifest.json
```

The Windows build workflow must:
1. Pin exact upstream source commits/tags and dependency versions.
2. Build ADB / Fastboot and QDL from source in isolated build jobs.
3. Run PE import inspection and identify every runtime DLL.
4. Generate a license inventory from actual shipped components.
5. Stage only the approved runtime files and license notices.
6. Generate SHA-256 hashes from the final staged bytes.
7. Embed the staged payload and manifest into the WPF single-file EXE.
8. Run source audit, build, tests and publish; then inspect the final artifact for the expected tool resource set.

No unpinned downloads, moving `latest` URLs, unknown mirrors or user-supplied executable dependencies are permitted in the bundled path.

## Runtime extraction contract

- Extract only to the current user's local application data directory.
- Use a versioned content fingerprint so upgrades never overwrite a running tool.
- Write to a staging directory, verify all SHA-256 hashes, then atomically promote it.
- Reject path traversal, unexpected file names, duplicate paths and unexpected resource entries.
- Keep license/notice files beside the runtime payload and expose them from Settings / About.
- Do not require administrator rights for extraction.
- Do not add telemetry, update checks or background application-to-internet communication. The separate user-triggered Platform-Tools download is documented in `NETWORK_POLICY.md` and is outside this embedded-toolchain plan.
- Resolve embedded tools first; allow a user-imported override only as an explicit advanced option.

## Device safety boundary

Bundling a host utility does not make every device operation universally safe or supported. The first milestone for bundled QDL is device detection and read-only identification. Partition reads/writes, erase, flashing, GPT edits and Firehose execution remain unavailable until device profiles, programmer provenance, storage geometry, XML validation, dry-run review and physical-device test coverage are established.

A Firehose programmer is not interchangeable across SoCs, storage types, board revisions or secure-boot configurations. In particular, a general Qualcomm QDL binary is not itself a programmer and does not contain a universal Firehose loader.

## Acceptance criteria

- One self-contained Windows x64 EXE contains ADB, Fastboot and QDL host resources.
- First launch extracts and verifies all resources offline.
- ADB and Fastboot enumerate supported device states using existing read-only probe logic.
- QDL can identify supported EDL interfaces using the selected installed driver backend; no flashing command is exposed in this milestone.
- The final EXE includes a complete licenses/notices view and a machine-readable tool manifest.
- CI validates the source pins, resource inventory, SHA-256 manifest, license inventory, tests and single-file output.
- No claim of physical-device compatibility is made until hardware tests are recorded.
