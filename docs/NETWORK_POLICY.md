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
- perform DNS lookups or open outbound TCP / UDP sockets;
- call remote APIs, remote configuration endpoints or license services;
- silently launch network-capable helper commands.

No network feature should be added to this release line without a separately reviewed product decision and visible user disclosure.

## Allowed local behavior

- USB communication with a connected Android device through locally installed host tools.
- Local file and directory selection, ZIP inspection, extraction to a temporary local directory and local SHA-256 verification.
- Local process launch of approved, hash-verified ADB / Fastboot binaries.
- Local settings and activity records.

USB device communication is distinct from application-to-internet communication.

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

SHA-256 hashes are calculated over the staged local files and checked before execution. This protects the staged package against later modification; it does not authenticate the original archive or establish its provenance. Users must import packages from sources they trust.

## Audit requirements

CI source audit must reject common HTTP, WebRequest, WebClient, socket and DNS APIs from application C# source. It must also reject new NuGet PackageReferences in the application project until their runtime behavior has been reviewed.

These checks are static safeguards, not a formal proof that an arbitrary future dependency has no network capability. Every new package, native library, helper process or startup component requires review. Release validation should also inspect the published binary and exercise the application with network access disabled.

## CI distinction

GitHub Actions may use network access on its hosted build runner to retrieve the source repository, .NET SDK and build dependencies. This is build infrastructure activity; it must not be added to the published AETHER TOOL EXE as runtime network behavior.

## Future product boundary

A future Advanced edition may evaluate online services, device support feeds or license-key validation. That would be a separate product stage with explicit disclosure, a published data-flow description and its own security review. It is not part of the current Community build.
