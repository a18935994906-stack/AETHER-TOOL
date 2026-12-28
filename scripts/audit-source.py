from pathlib import Path
import json
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
errors = []
checks = 0

def check(condition: bool, message: str) -> None:
    global checks
    checks += 1
    if not condition:
        errors.append(message)

required = [
    "Aether.Tool.sln",
    "Aether.Tool/Aether.Tool.csproj",
    "Aether.Tool/App.xaml",
    "Aether.Tool/App.xaml.cs",
    "Aether.Tool/MainWindow.xaml",
    "Aether.Tool/MainWindow.xaml.cs",
    "Aether.Tool/Infrastructure/ObservableObject.cs",
    "Aether.Tool/Infrastructure/AsyncRelayCommand.cs",
    "Aether.Tool/Models/NavigationItem.cs",
    "Aether.Tool/Models/LogEntry.cs",
    "Aether.Tool/Models/DeviceProbeSnapshot.cs",
    "Aether.Tool/Services/ProcessRunner.cs",
    "Aether.Tool/Services/ToolResolver.cs",
    "Aether.Tool/Services/DeviceProbeService.cs",
    "Aether.Tool/Services/IToolResolver.cs",
    "Aether.Tool/Services/IProcessRunner.cs",
    "Aether.Tool/Services/DeviceOutputParser.cs",
    "Aether.Tool/Services/CompositeToolResolver.cs",
    "Aether.Tool/Services/ToolPackageManager.cs",
    "Aether.Tool/Services/EmbeddedToolResolver.cs",
    "Aether.Tool/Services/EdlProbeService.cs",
    "Aether.Tool.Tests/EdlProbeServiceTests.cs",
    "Aether.Tool/Assets/EmbeddedToolchain/manifest.json",
    "scripts/prepare-embedded-toolchain.ps1",
    "Aether.Tool.Tests/EmbeddedToolResolverTests.cs",
    "Aether.Tool.Tests/DeviceProbeServiceTests.cs",
    "Aether.Tool.Tests/ToolPackageManagerTests.cs",
    "Aether.Tool.Tests/Aether.Tool.Tests.csproj",
    "Aether.Tool.Tests/DeviceOutputParserTests.cs",
    "Aether.Tool.Tests/ToolResolverTests.cs",
    "Aether.Tool/ViewModels/MainWindowViewModel.cs",
    "Aether.Tool/Assets/Tools/tool-manifest.json",
]
for relative in required:
    check((ROOT / relative).is_file(), f"Required file missing: {relative}")

for path in list((ROOT / "Aether.Tool").rglob("*.xaml")) + list((ROOT / "Aether.Tool").rglob("*.csproj")) + list((ROOT / "Aether.Tool.Tests").rglob("*.csproj")) + list((ROOT / "Aether.Tool").rglob("*.manifest")):
    try:
        ET.parse(path)
        check(True, "")
    except ET.ParseError as exc:
        check(False, f"Malformed XML: {path.relative_to(ROOT)}: {exc}")

project = (ROOT / "Aether.Tool/Aether.Tool.csproj").read_text(encoding="utf-8")
check("<TargetFramework>net10.0-windows</TargetFramework>" in project, ".NET 10 Windows target missing")
check("<UseWPF>true</UseWPF>" in project, "WPF is not enabled")
check("<PackageReference" not in project, "Application project must not add unreviewed external NuGet dependencies")

network_api_patterns = [
    (r"\bHttpClient\b", "HttpClient"),
    (r"\bWebClient\b", "WebClient"),
    (r"\bHttpWebRequest\b", "HttpWebRequest"),
    (r"\bWebRequest\b", "WebRequest"),
    (r"\b(?:Socket|TcpClient|UdpClient|NetworkStream)\b", "socket networking"),
    (r"\bDns\.", "DNS lookup"),
    (r"\bSystem\.Net\.(?:Http|Dns)\b", "System.Net networking"),
]
for source_path in (ROOT / "Aether.Tool").rglob("*.cs"):
    source_text = source_path.read_text(encoding="utf-8")
    for pattern, label in network_api_patterns:
        check(re.search(pattern, source_text) is None,
              f"Application source must remain offline; found {label} in {source_path.relative_to(ROOT)}")
check("<PlatformTarget>x64</PlatformTarget>" in project, "x64 platform target missing")
check("tool-manifest.json" in project and "CopyToOutputDirectory" in project, "Tool manifest is not copied to output")
check("EmbeddedResource" in project and "Aether.Toolchain.manifest.json" in project,
      "Embedded toolchain manifest must be embedded into the EXE")
check("Assets\\EmbeddedToolchain\\**\\*" in project,
      "Embedded tool payload files must be included in the EXE")
check("Aether.Toolchain.%(RecursiveDir)%(Filename)%(Extension)" in project,
      "Embedded tool resource names must use a stable manifest prefix")

runner = (ROOT / "Aether.Tool/Services/ProcessRunner.cs").read_text(encoding="utf-8")
check("UseShellExecute = false" in runner, "Process runner must not use shell execution")
check("ArgumentList.Add" in runner, "Process arguments must be passed as discrete tokens")
check("Kill(entireProcessTree: true)" in runner, "Timed-out process tree is not terminated")

resolver = (ROOT / "Aether.Tool/Services/ToolResolver.cs").read_text(encoding="utf-8")
check("SHA256.HashDataAsync" in resolver, "SHA-256 validation missing")
check("FixedTimeEquals" in resolver, "Constant-time hash comparison missing")
embedded_resolver = (ROOT / "Aether.Tool/Services/EmbeddedToolResolver.cs").read_text(encoding="utf-8")
check("GetManifestResourceStream" in embedded_resolver,
      "Embedded tools must be read from assembly resources")
check("IncrementalHash.CreateHash" in embedded_resolver and "FixedTimeEquals" in embedded_resolver,
      "Embedded tool extraction must verify SHA-256 before promotion")
check("Directory.Move(stagingDirectory, toolDirectory)" in embedded_resolver,
      "Embedded tool extraction must promote a staged directory atomically")
check("256L * 1024 * 1024" in embedded_resolver and "512L * 1024 * 1024" in embedded_resolver,
      "Embedded tool extraction must enforce per-file and total size caps")
check("char.IsAsciiLetterOrDigit" in embedded_resolver,
      "Embedded tool IDs must be restricted to safe identifiers")
check("Path.GetFullPath" in resolver, "Normalized path validation missing")
check("Path.IsPathRooted" in resolver, "Absolute tool paths must be rejected")
check("TryGetProperty" in resolver, "Manifest fields must be validated without unsafe property access")
check("public ToolResolver(string? baseDirectory = null)" in resolver,
      "ToolResolver must support isolated test directories")
resolver_tests = (ROOT / "Aether.Tool.Tests/ToolResolverTests.cs").read_text(encoding="utf-8")
for test_name in ("RejectsEmptyHash", "RejectsMalformedHash", "RejectsHashMismatch",
                  "AcceptsMatchingHash", "RejectsPathOutsideApplicationDirectory",
                  "ReturnsNullForMalformedManifest", "ReturnsNullForWrongManifestValueTypes"):
    check(test_name in resolver_tests, f"ToolResolver test missing: {test_name}")

probe = (ROOT / "Aether.Tool/Services/DeviceProbeService.cs").read_text(encoding="utf-8")
snapshot = (ROOT / "Aether.Tool/Models/DeviceProbeSnapshot.cs").read_text(encoding="utf-8")
check("int? AdbDeviceCount" in snapshot and "int? FastbootDeviceCount" in snapshot,
      "Unavailable probe counts must be represented as unknown, not zero")
check("扫描未执行或未完成" in probe and "请查看 ADB / Fastboot 工具状态" in probe,
      "Probe summary must distinguish missing tools from an empty scan")
view_model = (ROOT / "Aether.Tool/ViewModels/MainWindowViewModel.cs").read_text(encoding="utf-8")
check("当前 0 不代表设备未连接" in view_model,
      "UI log must explain when a scan was not executed")
check('"devices", "-l"' in probe, "ADB probe must remain devices -l only (with an isolated local server port)")
check('["devices"]' in probe, "Fastboot probe must remain devices only")
for forbidden in ('"flash"', '"erase"', '"reboot"', '"set_active"', '"format"', '"oem"'):
    check(forbidden not in probe.lower(), f"Device probe contains a non-read-only command argument: {forbidden}")

manifest_path = ROOT / "Aether.Tool/Assets/Tools/tool-manifest.json"
try:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    tools = manifest.get("tools", {})
    for tool_id in ("adb", "fastboot"):
        entry = tools.get(tool_id, {})
        digest = entry.get("sha256", "")
        check(digest == "" or (len(digest) == 64 and re.fullmatch(r"[0-9a-fA-F]{64}", digest) is not None),
              f"Invalid SHA-256 in manifest for {tool_id}")
except (json.JSONDecodeError, OSError) as exc:
    check(False, f"Invalid tool manifest: {exc}")

workflow = (ROOT / ".github/workflows/windows-build.yml")
check(workflow.is_file(), "Windows build workflow missing")
check("prepare-embedded-toolchain.ps1" in workflow_text,
      "Build workflow must stage and hash embedded tool resources before compilation")
check("repository: qualcomm/qdl" in workflow_text and "ref: v2.9.1" in workflow_text,
      "QDL source build must pin the reviewed upstream release")
check("msys2/setup-msys2@v2" in workflow_text,
      "QDL Windows source build must use the documented MSYS2 environment")
check("aether-qdl-win-x64" in workflow_text,
      "QDL host payload must be transferred into the offline app build")
workflow_text = workflow.read_text(encoding="utf-8")
check("-p:DebugType=None" in workflow_text and "-p:DebugSymbols=false" in workflow_text,
      "Preview package must exclude PDB debug symbols")
main_vm = (ROOT / "Aether.Tool/ViewModels/MainWindowViewModel.cs").read_text(encoding="utf-8")
main_xaml = (ROOT / "Aether.Tool/MainWindow.xaml").read_text(encoding="utf-8")
check('Content="{Binding SelectedNavigationItem.Id}"' in main_xaml,
      "Workspace content must follow the selected navigation item")
package_manager = (ROOT / "Aether.Tool/Services/ToolPackageManager.cs").read_text(encoding="utf-8")
check("SHA256.HashDataAsync" in package_manager, "User-imported tool files must be hashed")
check("ImportFromZipAsync" in package_manager, "Offline Platform-Tools ZIP import is missing")
check("ZipArchive" in package_manager, "ZIP import must use archive parsing rather than shell extraction")
check("MaxArchiveEntries" in package_manager and "MaxExpandedArchiveBytes" in package_manager,
      "ZIP entry count and expanded-size limits are missing")
check("ExternalAttributes" in package_manager, "ZIP symlink/reparse-point checks are missing")
check('Path.Combine(_rootDirectory, "Assets", "Tools", "tool-manifest.json")' in package_manager,
      "User-imported tool manifest must be stored in the managed user-data root")
check('WINUSB.DLL' in package_manager, "Windows system WINUSB.DLL must not be copied into the app data package")
check("fastboot.exe" in package_manager and "adb.exe" in package_manager,
      "Local tool import must require both ADB and Fastboot")
check("CompositeToolResolver" in (ROOT / "Aether.Tool/MainWindow.xaml.cs").read_text(encoding="utf-8"),
      "Application must resolve user-staged tools before bundled tools")

process_runner = (ROOT / "Aether.Tool/Services/ProcessRunner.cs").read_text(encoding="utf-8")
check('startInfo.Environment["ADB_MDNS"] = "0"' in process_runner,
      "AETHER-launched ADB server must disable wireless mDNS discovery")
check("GetAvailableLoopbackPort" in probe and "TcpListener(IPAddress.Loopback, 0)" in probe,
      "ADB probe must use an isolated loopback-only server port")
check('"kill-server"' in probe and "CancellationToken.None" in probe,
      "ADB probe must attempt to stop its temporary local server")
check("System.Net.Sockets" in probe and "IPAddress.Loopback" in probe,
      "Any socket use for ADB must remain loopback-only")
package_tests = (ROOT / "Aether.Tool.Tests/ToolPackageManagerTests.cs").read_text(encoding="utf-8")
check("RejectsMissingFastbootWithoutReplacingManifest" in package_tests,
      "Tool import must test rejection of incomplete packages")
check("ImportFromDirectoryAsync_StagesOnlyToolsDllsAndNoticesWithHashes" in package_tests,
      "Tool import payload and hash test missing")
for test_name in ("ImportFromZipAsync_StagesOnlyPlatformToolsPayloadWithHashes",
                  "ImportFromZipAsync_RejectsPathTraversal",
                  "ImportFromZipAsync_RejectsCaseInsensitiveDuplicateEntries",
                  "ImportFromZipAsync_RejectsArchiveWithoutFastboot"):
    check(test_name in package_tests, f"ZIP importer security test missing: {test_name}")
check('Click="ImportTools_Click"' in main_xaml,
      "Settings workspace must expose the local Platform-Tools directory import action")
check('Click="ImportToolsZip_Click"' in main_xaml,
      "Settings workspace must expose the local Platform-Tools ZIP import action")
check("InstallOfficialTools_Click" not in main_xaml and "下载并安装官方" not in main_xaml,
      "Online installer UI must not be exposed in the offline Community build")
check("ImportToolsFromZipAsync" in view_model, "ViewModel ZIP import path missing")
edl_service = (ROOT / "Aether.Tool/Services/EdlProbeService.cs").read_text(encoding="utf-8")
check('qdlPath, ["list"]' in edl_service,
      "EDL discovery must use the QDL list-only command")
for forbidden_edl_command in ('"flash"', '"erase"', '"write"', '"read"', '"reset"'):
    check(forbidden_edl_command not in edl_service.lower(),
          f"EDL discovery service must not expose command: {forbidden_edl_command}")
edl_tests = (ROOT / "Aether.Tool.Tests/EdlProbeServiceTests.cs").read_text(encoding="utf-8")
for test_name in ("UsesOnlyReadOnlyListCommand", "DoesNotRunWhenQdlIsMissing",
                  "ReportsDriverOrConnectionFailureWithoutWriteCommands"):
    check(test_name in edl_tests, f"EDL probe test missing: {test_name}")
embedded_tests = (ROOT / "Aether.Tool.Tests/EmbeddedToolResolverTests.cs").read_text(encoding="utf-8")
for test_name in ("ExtractsEmbeddedResourceAndVerifiesHash",
                  "ReturnsNullForUnknownTool",
                  "ReturnsNullWhenManifestResourceIsMissing"):
    check(test_name in embedded_tests, f"Embedded resolver test missing: {test_name}")

for page in ("home", "device", "fastboot", "edl", "backup", "settings"):
    check(f'<DataTrigger Binding="{{Binding}}" Value="{page}">' in main_xaml,
          f"Dedicated workspace content trigger missing: {page}")

for page in ("home", "device", "fastboot", "edl", "backup", "settings"):
    check(f'"{page}"' in main_vm, f"Workspace navigation entry missing: {page}")

test_project = (ROOT / "Aether.Tool.Tests/Aether.Tool.Tests.csproj").read_text(encoding="utf-8")
check("<IsTestProject>true</IsTestProject>" in test_project, "Unit test project is not marked as a test project")
check("xunit" in test_project.lower(), "xUnit test dependency missing")
check("Aether.Tests.EmbeddedToolchain.manifest.json" in test_project,
      "Embedded resolver test manifest must be compiled as a test resource")

parser = (ROOT / "Aether.Tool/Services/DeviceOutputParser.cs").read_text(encoding="utf-8")
check("CountAdbDevicesInState" in parser, "ADB device state classifier missing")
check("unauthorized" in (ROOT / "Aether.Tool.Tests/DeviceOutputParserTests.cs").read_text(encoding="utf-8"),
      "ADB unauthorized state test missing")
probe_tests = (ROOT / "Aether.Tool.Tests/DeviceProbeServiceTests.cs").read_text(encoding="utf-8")
check("LeavesCountsUnknownWhenNeitherToolIsAvailable" in probe_tests,
      "Missing-tool probe behavior test missing")
check("ContinuesFastbootScanWhenAdbLaunchFails" in probe_tests,
      "Independent probe failure test missing")

check('StringComparison.Ordinal' in parser, "ADB state comparison must be exact")
check('StringComparison.OrdinalIgnoreCase' in parser, "Fastboot state comparison missing")

print(f"Source audit: {checks - len(errors)} passed, {len(errors)} failed.")
if errors:
    for error in errors:
        print(f"ERROR: {error}")
    sys.exit(1)
print("Audit scope: XML structure, WPF target, offline-only application networking boundary, manifest, hash-gated tool resolution, ZIP import safety, process safety, read-only probe boundary and workspace entries.")
