# AETHER TOOL Community — Network Policy

Status: policy for the current Community preview  
Last reviewed: 2026-12-28

## Product promise

AETHER TOOL Community is a local Windows desktop application. It must not initiate external network communication during normal use. It does not require an account, backend, activation key, license server or remote configuration.

## Prohibited application behavior

The Community application must not:

- download tools or other executable content;
- check for updates or fetch remote version metadata;
- send telemetry, analytics, crash reports or diagnostic logs;
- perform DNS lookups or open TCP / UDP sockets to non-loopback destinations;
- call remote APIs, remote configuration endpoints or license services;
- silently launch network-capable helper commands.

No network feature should be added to this release line without a separately reviewed product decision and visible user disclosure.

## Allowed local behavior

- USB communication with a connected Android device through locally installed host tools.
- Local file and directory selection, ZIP inspection, extraction to a temporary local directory and local SHA-256 verification.
- Local process launch of user-imported, hash-verified ADB / Fastboot binaries.
- Local settings and activity records.
- A transient TCP listener bound explicitly to `IPAddress.Loopback` and port 0, used only to reserve an available local port for an isolated ADB server instance.

USB device communication is distinct from application-to-internet communication. The ADB server communicates with its client through localhost; Android's documentation describes the default ADB server as listening on local TCP port 5037. AETHER uses a separate ephemeral loopback port rather than a pre-existing global ADB server, passes `ADB_MDNS=0` to the ADB process, and sends `kill-server` to that same isolated port after each probe. The temporary local server is intended to be stopped even when a probe fails or is cancelled.

Android documents mDNS as the discovery mechanism for wireless-debugging devices, and documents that `ADB_MDNS=1` enables mDNS when disabled. AETHER sets the variable to `0` for the isolated probe. References: [ADB architecture and local server](https://developer.android.com/tools/adb) · [ADB mDNS configuration](https://developer.android.google.cn/tools/adb?hl=en).

## Tool import

The user explicitly selects a local Platform-Tools ZIP archive or extracted directory. AETHER TOOL does not obtain the archive for the user.

The ZIP importer enforces:
- a `platform-tools/` root directory;
- no absolute paths, drive prefixes, dot segments or nested payload files;
- case-insensitive duplicate-name rejection;
- symbolic-link and reparse-point rejection;
- maximum archive size of 100 MB;
- maximum of 512 ZIP entries;
- maximum of 50 MB per entry and 200 MB total expanded data.

The importer extracts only ADB, Fastboot, adjacent DLLs other than Windows system `WINUSB.DLL`, license / notice files and `source.properties`. Other executables are not copied.

SHA-256 hashes are calculated over the staged local files and checked before execution. This protects the staged package against later modification; it does not authenticate the original archive or establish its provenance. A user-supplied executable is not sandboxed by this application, so users must import packages from sources they trust. AETHER's own source-level network restrictions cannot prove that an arbitrary modified ADB binary has no independent network behavior.

## Audit requirements

CI source audit must reject common HTTP, WebRequest, WebClient, socket and DNS APIs from application C# source. It must also reject new NuGet PackageReferences in the application project until their runtime behavior has been reviewed.

These checks are static safeguards, not a formal proof that an arbitrary future dependency has no network capability. Every new package, native library, helper process or startup component requires review. Release validation should also inspect the published binary and exercise the application with network access disabled.

## CI distinction

GitHub Actions may use network access on its hosted build runner to retrieve the source repository, .NET SDK and build dependencies. This is build infrastructure activity; it must not be added to the published AETHER TOOL EXE as runtime network behavior.

## Future product boundary

A future Advanced edition may evaluate online services, device support feeds or license-key validation. That would be a separate product stage with explicit disclosure, a published data-flow description and its own security review. It is not part of the current Community build.
