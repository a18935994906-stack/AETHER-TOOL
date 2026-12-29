# AETHER TOOL Community — Network Policy

Status: policy for the current Community preview  
Last reviewed: 2026-12-28

## Product promise

AETHER TOOL Community is a local Windows desktop application. It does not require an account, backend, activation key, license server or remote configuration. It has no background network behavior. The sole user-triggered download is the fixed Windows Platform-Tools package described below.

## Prohibited application behavior

The Community application must not:

- check for updates or fetch remote version metadata;
- send telemetry, analytics, crash reports or diagnostic logs;
- perform DNS lookups or open TCP / UDP sockets to non-loopback destinations;
- call remote APIs, remote configuration endpoints or license services;
- silently launch network-capable helper commands.

No other network feature should be added to this release line without a separately reviewed product decision and visible user disclosure.

## Allowed local behavior

- USB communication with a connected Android device through locally installed host tools.
- Local file and directory selection, ZIP inspection, extraction to a temporary local directory and local SHA-256 verification.
- Local process launch of user-staged, hash-verified ADB / Fastboot binaries.
- Local settings and activity records.
- A transient TCP listener bound explicitly to `IPAddress.Loopback` and port 0, used only to reserve an available local port for an isolated ADB server instance.
- One explicit HTTPS GET to `https://mirrors.cloud.tencent.com/AndroidSDK/platform-tools_r37.0.3-win.zip`, available only after the user accepts the Android SDK license and clicks the Settings download button. The app rejects redirects, requires the pinned 8,188,601-byte archive, verifies SHA-256 `89d108360a3bf2924d3bea837239edaccc22fd6ff5befd3787c4348a9fe4f09d`, then passes the verified bytes to the safe ZIP importer. It does not fetch metadata or try another download host. The separate Settings hyperlink opens the Android license and release notes in the user's browser.

USB device communication is distinct from application-to-internet communication. The ADB server communicates with its client through localhost; Android's documentation describes the default ADB server as listening on local TCP port 5037. AETHER uses a separate ephemeral loopback port rather than a pre-existing global ADB server, passes `ADB_MDNS=0` to the ADB process, and sends `kill-server` to that same isolated port after each probe. The temporary local server is intended to be stopped even when a probe fails or is cancelled.

Android documents mDNS as the discovery mechanism for wireless-debugging devices, and documents that `ADB_MDNS=1` enables mDNS when disabled. AETHER sets the variable to `0` for the isolated probe. References: [ADB architecture and local server](https://developer.android.com/tools/adb) · [ADB mDNS configuration](https://developer.android.google.cn/tools/adb?hl=en).

## Tool import

The user may explicitly select a local Platform-Tools ZIP archive or extracted directory, or accept the Android SDK license and click the pinned Tencent Cloud download action. The downloader validates the whole archive before the existing importer processes it. The temporary archive is deleted when the operation completes or fails.

The ZIP importer enforces:
- a `platform-tools/` root directory;
- no absolute paths, drive prefixes, dot segments or nested payload files;
- case-insensitive duplicate-name rejection;
- symbolic-link and reparse-point rejection;
- maximum archive size of 100 MB;
- maximum of 512 ZIP entries;
- maximum of 50 MB per entry and 200 MB total expanded data.

The importer extracts only ADB, Fastboot, adjacent DLLs other than Windows system `WINUSB.DLL`, license / notice files and `source.properties`. Other executables are not copied.

The downloaded archive SHA-256 is pinned to the upstream Windows package hash, then per-file SHA-256 values are generated over staged local files and checked before execution. For local imports, the per-file hashes protect the staged package against later modification but do not authenticate the archive or establish its provenance. A user-supplied or downloaded executable is not sandboxed by this application; users should use a trusted Platform-Tools source. AETHER's own source-level network restrictions cannot prove that an arbitrary modified ADB binary has no independent network behavior.

## Audit requirements

CI source audit must reject common HTTP, WebRequest, WebClient, socket and DNS APIs from every application C# file except the dedicated Platform-Tools downloader. It must verify that downloader's only URL is the exact Tencent URL, along with its no-redirect setting, fixed length, fixed SHA-256 and handoff to the safe ZIP importer. It must also reject new NuGet PackageReferences in the application project until their runtime behavior has been reviewed.

These checks are static safeguards, not a formal proof that an arbitrary future dependency has no network capability. Every new package, native library, helper process or startup component requires review. Release validation should also inspect the published binary and confirm that the explicit download is limited to the pinned URL.

## CI distinction

GitHub Actions may use network access on its hosted build runner to retrieve the source repository, .NET SDK and build dependencies. This is build infrastructure activity; it must not be added to the published AETHER TOOL EXE as runtime network behavior.

## Future product boundary

A future Advanced edition may evaluate online services, device support feeds or license-key validation. That would be a separate product stage with explicit disclosure, a published data-flow description and its own security review. It is not part of the current Community build.
