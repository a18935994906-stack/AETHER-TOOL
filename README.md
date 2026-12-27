# AETHER TOOL

**Beyond the Bootloader.**  
Android Device Engineering Suite.

A Windows desktop workbench for Android device engineering and maintenance. AETHER TOOL is organized around graphical task workspaces instead of exposing raw command-line tools to the user.

## v0.3.0 Windows x64 Preview

<badge color="success">CI build passed</badge>

- Target: Windows x64
- UI: .NET 10 / WPF
- Packaging: self-contained, single-file EXE
- Build: [GitHub Actions run #30](https://github.com/a18935994906-stack/AETHER-TOOL/actions/runs/52152037633)
- Artifact: `AETHER-TOOL-Windows-x64-preview`

The Actions artifact contains the preview executable and a generated SHA-256 checksum file. The artifact is retained for 14 days by GitHub Actions.

## Current workspaces

1. Home overview
2. Device management
3. Fastboot / FB
4. Qualcomm EDL / 9008
5. Backup & history
6. Settings

The current UI includes workspace navigation, connection status cards, a read-only device probe action and recent activity entries.

## Implemented

- WPF shell with six workspace navigation entries.
- Dark graphite / cool-blue interface foundation.
- MVVM property notification and asynchronous command helper.
- Background process runner using discrete argument tokens and no shell execution.
- Process timeout handling and process-tree termination.
- Local tool manifest with normalized-path checks and SHA-256 verification.
- Read-only ADB discovery through `adb devices -l` and Fastboot discovery through `fastboot devices`.
- Windows x64 CI build, self-contained single-file publish and SHA-256 generation.

## Not included / not implemented

- ADB and Fastboot host binaries are not bundled in this preview. Their manifest hashes are intentionally empty, so device probing reports that the tools are not ready until approved binaries are staged and verified.
- Qualcomm 9008 USB enumeration and QDL communication are not connected.
- No device-specific Firehose programmer profiles are included.
- No partition read/write, flashing, erasing, rebooting, booting, GPT editing or XML execution is exposed.
- The application does not install USB drivers.
- No physical-device compatibility or Windows DPI test is claimed yet.

A successful CI build validates compilation and packaging only; it does not validate hardware support.

## Build locally

On Windows x64 with the .NET 10 SDK:

```powershell
dotnet restore .\Aether.Tool.sln
dotnet build .\Aether.Tool.sln -c Release --no-restore
dotnet publish .\Aether.Tool\Aether.Tool.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\artifacts\preview
```

## Product principles

- The UI adapts to the user; the user should not need to operate raw host commands.
- Tools must be present in the application package and verified before execution.
- Device-specific payloads must be matched to a verified device profile.
- Unsupported capabilities must be labeled as unavailable, not presented as working controls.
