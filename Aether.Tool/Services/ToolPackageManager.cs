using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Aether.Tool.Services;

public sealed record ToolPackageImportResult(
    string PackageVersion,
    string PackageFingerprint,
    int ImportedFileCount,
    string DestinationDirectory);

public sealed class ToolPackageManager
{
    private readonly string _rootDirectory;

    public ToolPackageManager(string rootDirectory)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
            throw new ArgumentException("A tool package root directory is required.", nameof(rootDirectory));

        _rootDirectory = Path.GetFullPath(rootDirectory);
    }

    public string GetInstalledSummary()
    {
        var manifestPath = Path.Combine(_rootDirectory, "Assets", "Tools", "tool-manifest.json");
        if (!File.Exists(manifestPath))
            return "尚未导入本地 Platform-Tools；ADB / Fastboot 当前不可用。";

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var root = document.RootElement;
            var version = root.TryGetProperty("sourcePackageVersion", out var versionElement)
                ? versionElement.GetString()
                : null;
            var fingerprint = root.TryGetProperty("packageFingerprint", out var fingerprintElement)
                ? fingerprintElement.GetString()
                : null;

            var displayVersion = string.IsNullOrWhiteSpace(version) ? "版本未知" : version;
            var displayFingerprint = string.IsNullOrWhiteSpace(fingerprint)
                ? string.Empty
                : $" · {fingerprint[..Math.Min(12, fingerprint.Length)]}";
            return $"已导入本地 Platform-Tools（{displayVersion}{displayFingerprint}）；执行前会逐项校验 SHA-256。";
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return "本地工具清单无法读取；设备探测会拒绝执行未通过校验的工具。";
        }
    }

    private const long MaxArchiveBytes = 100L * 1024 * 1024;
    private const long MaxArchiveEntryBytes = 50L * 1024 * 1024;
    private const long MaxExpandedArchiveBytes = 200L * 1024 * 1024;
    private const int MaxArchiveEntries = 512;

    public async Task<ToolPackageImportResult> ImportFromZipAsync(
        string archivePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(archivePath))
            throw new ArgumentException("请选择本地 Platform-Tools ZIP 文件。", nameof(archivePath));

        var fullArchivePath = Path.GetFullPath(archivePath);
        var archiveInfo = new FileInfo(fullArchivePath);
        if (!archiveInfo.Exists)
            throw new FileNotFoundException("所选 ZIP 文件不存在。", fullArchivePath);
        if (archiveInfo.Length <= 0 || archiveInfo.Length > MaxArchiveBytes)
            throw new InvalidDataException("ZIP 文件为空或超过 100 MB 安全上限。");

        var temporaryDirectory = Path.Combine(
            Path.GetTempPath(), "AetherToolImport", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            await using var archiveStream = new FileStream(
                fullArchivePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, leaveOpen: false);

            if (archive.Entries.Count == 0 || archive.Entries.Count > MaxArchiveEntries)
                throw new InvalidDataException("ZIP 文件条目数量异常。");

            var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long expandedBytes = 0;

            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var normalizedName = entry.FullName.Replace('\\', '/');
                if (string.IsNullOrWhiteSpace(normalizedName)
                    || normalizedName.StartsWith("/", StringComparison.Ordinal)
                    || normalizedName.Contains(':', StringComparison.Ordinal)
                    || normalizedName.Contains('\0'))
                    throw new InvalidDataException("ZIP 中包含不安全的路径。");

                var segments = normalizedName.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (segments.Length == 0
                    || segments.Any(segment => segment is "." or "..")
                    || !string.Equals(segments[0], "platform-tools", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"ZIP 条目不属于 platform-tools 根目录：{entry.FullName}");

                var isDirectory = normalizedName.EndsWith("/", StringComparison.Ordinal);
                var canonicalName = normalizedName.TrimEnd('/');
                if (!seenEntries.Add(canonicalName))
                    throw new InvalidDataException($"ZIP 中存在重复文件名：{entry.FullName}");

                if (isDirectory)
                    continue;

                if (segments.Length != 2)
                    throw new InvalidDataException($"不接受 Platform-Tools 根目录以外的嵌套文件：{entry.FullName}");

                var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
                if (unixFileType == 0xA000
                    || (((FileAttributes)entry.ExternalAttributes & FileAttributes.ReparsePoint) != 0))
                    throw new InvalidDataException($"ZIP 中不接受符号链接或重解析点：{entry.FullName}");

                if (entry.Length < 0 || entry.Length > MaxArchiveEntryBytes
                    || entry.Length > MaxExpandedArchiveBytes - expandedBytes)
                    throw new InvalidDataException("ZIP 展开内容超过安全限制。");

                expandedBytes += entry.Length;

                var fileName = segments[1];
                if (!IsImportableArchiveFile(fileName))
                    continue;

                var destinationPath = Path.Combine(temporaryDirectory, fileName);
                await using var input = entry.Open();
                await using var output = new FileStream(
                    destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    81920, FileOptions.Asynchronous | FileOptions.SequentialScan);

                var buffer = new byte[81920];
                long copiedBytes = 0;
                while (true)
                {
                    var read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                    if (read == 0)
                        break;

                    copiedBytes += read;
                    if (copiedBytes > entry.Length || copiedBytes > MaxArchiveEntryBytes)
                        throw new InvalidDataException($"ZIP 条目实际展开大小异常：{entry.FullName}");

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }

                if (copiedBytes != entry.Length)
                    throw new InvalidDataException($"ZIP 条目长度校验失败：{entry.FullName}");
            }

            if (!File.Exists(Path.Combine(temporaryDirectory, "adb.exe"))
                || !File.Exists(Path.Combine(temporaryDirectory, "fastboot.exe")))
                throw new FileNotFoundException("ZIP 的 platform-tools 根目录中必须同时包含 adb.exe 和 fastboot.exe。");

            return await ImportFromDirectoryAsync(temporaryDirectory, cancellationToken);
        }
        finally
        {
            try
            {
                if (Directory.Exists(temporaryDirectory))
                    Directory.Delete(temporaryDirectory, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsImportableArchiveFile(string fileName)
    {
        if (string.Equals(fileName, "WINUSB.DLL", StringComparison.OrdinalIgnoreCase))
            return false;

        return string.Equals(fileName, "adb.exe", StringComparison.OrdinalIgnoreCase)
               || string.Equals(fileName, "fastboot.exe", StringComparison.OrdinalIgnoreCase)
               || (string.Equals(Path.GetExtension(fileName), ".dll", StringComparison.OrdinalIgnoreCase)
                   || IsLicenseOrMetadataFile(fileName));
    }

    public async Task<ToolPackageImportResult> ImportFromDirectoryAsync(
        string sourceDirectory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceDirectory))
            throw new ArgumentException("请选择包含 adb.exe 和 fastboot.exe 的目录。", nameof(sourceDirectory));

        var sourceRoot = Path.GetFullPath(sourceDirectory);
        if (!Directory.Exists(sourceRoot))
            throw new DirectoryNotFoundException("所选 Platform-Tools 目录不存在。");

        var adbPath = Path.Combine(sourceRoot, "adb.exe");
        var fastbootPath = Path.Combine(sourceRoot, "fastboot.exe");
        if (!File.Exists(adbPath) || !File.Exists(fastbootPath))
            throw new FileNotFoundException("同一目录中必须同时包含 adb.exe 和 fastboot.exe。");

        var selectedFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["adb.exe"] = adbPath,
            ["fastboot.exe"] = fastbootPath
        };

        foreach (var filePath in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileName(filePath);

            var isDll = string.Equals(Path.GetExtension(name), ".dll", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(name, "WINUSB.DLL", StringComparison.OrdinalIgnoreCase);
            var isNotice = IsLicenseOrMetadataFile(name);

            if (isDll || isNotice)
                selectedFiles.TryAdd(name, filePath);
        }

        foreach (var sourceFile in selectedFiles.Values)
        {
            var attributes = File.GetAttributes(sourceFile);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"不接受链接文件：{Path.GetFileName(sourceFile)}");
        }

        var fileHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in selectedFiles.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var stream = File.OpenRead(item.Value);
            var digest = await SHA256.HashDataAsync(stream, cancellationToken);
            fileHashes[item.Key] = Convert.ToHexString(digest).ToLowerInvariant();
        }

        var fingerprintText = string.Join(
            "\n",
            fileHashes.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
                .Select(item => $"{item.Key.ToLowerInvariant()}|{item.Value}"));
        var fingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(fingerprintText))).ToLowerInvariant();

        var packageVersion = await ReadPackageVersionAsync(
            Path.Combine(sourceRoot, "source.properties"), cancellationToken);

        var toolsRoot = Path.Combine(_rootDirectory, "tools");
        Directory.CreateDirectory(toolsRoot);

        var packageDirectory = Path.Combine(toolsRoot, fingerprint);
        if (Directory.Exists(packageDirectory))
        {
            await VerifyExistingPackageAsync(packageDirectory, fileHashes, cancellationToken);
        }
        else
        {
            var stagingDirectory = Path.Combine(toolsRoot, ".staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stagingDirectory);

            try
            {
                foreach (var item in selectedFiles)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var destinationPath = Path.Combine(stagingDirectory, item.Key);

                    await using (var source = new FileStream(
                                     item.Value, FileMode.Open, FileAccess.Read, FileShare.Read,
                                     81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
                    await using (var destination = new FileStream(
                                     destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                                     81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
                    {
                        await source.CopyToAsync(destination, cancellationToken);
                    }

                    await using var stagedFile = File.OpenRead(destinationPath);
                    var stagedDigest = Convert.ToHexString(
                        await SHA256.HashDataAsync(stagedFile, cancellationToken)).ToLowerInvariant();
                    if (!string.Equals(stagedDigest, fileHashes[item.Key], StringComparison.Ordinal))
                        throw new IOException($"导入期间文件发生变化：{item.Key}");
                }

                Directory.Move(stagingDirectory, packageDirectory);
            }
            catch
            {
                if (Directory.Exists(stagingDirectory))
                    Directory.Delete(stagingDirectory, recursive: true);
                throw;
            }
        }

        var relativePackagePath = Path.Combine("tools", fingerprint).Replace(Path.DirectorySeparatorChar, '/');
        var manifestDirectory = Path.Combine(_rootDirectory, "Assets", "Tools");
        Directory.CreateDirectory(manifestDirectory);
        var manifestPath = Path.Combine(manifestDirectory, "tool-manifest.json");
        var temporaryManifestPath = manifestPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

        var manifest = new
        {
            schemaVersion = 1,
            packageVersion = "0.3.0",
            importMode = "user-provided",
            sourcePackageVersion = packageVersion,
            packageFingerprint = fingerprint,
            payloadFiles = fileHashes.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray(),
            tools = new
            {
                adb = new
                {
                    path = $"{relativePackagePath}/adb.exe",
                    sha256 = fileHashes["adb.exe"]
                },
                fastboot = new
                {
                    path = $"{relativePackagePath}/fastboot.exe",
                    sha256 = fileHashes["fastboot.exe"]
                }
            }
        };

        try
        {
            var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(temporaryManifestPath, json, cancellationToken);
            File.Move(temporaryManifestPath, manifestPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryManifestPath))
                File.Delete(temporaryManifestPath);
        }

        return new ToolPackageImportResult(
            packageVersion,
            fingerprint,
            fileHashes.Count,
            packageDirectory);
    }

    private static bool IsLicenseOrMetadataFile(string fileName) =>
        string.Equals(fileName, "source.properties", StringComparison.OrdinalIgnoreCase)
        || fileName.StartsWith("NOTICE", StringComparison.OrdinalIgnoreCase)
        || fileName.StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase)
        || fileName.StartsWith("COPYING", StringComparison.OrdinalIgnoreCase);

    private static async Task<string> ReadPackageVersionAsync(
        string sourcePropertiesPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(sourcePropertiesPath))
            return "Unknown";

        var lines = await File.ReadAllLinesAsync(sourcePropertiesPath, cancellationToken);
        const string prefix = "Pkg.Revision=";
        var revision = lines.FirstOrDefault(line =>
            line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        return revision is null ? "Unknown" : revision[prefix.Length..].Trim();
    }

    private static async Task VerifyExistingPackageAsync(
        string packageDirectory,
        IReadOnlyDictionary<string, string> expectedHashes,
        CancellationToken cancellationToken)
    {
        foreach (var item in expectedHashes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(packageDirectory, item.Key);
            if (!File.Exists(path))
                throw new InvalidDataException($"已存在的工具包缺少文件：{item.Key}");

            await using var stream = File.OpenRead(path);
            var digest = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)).ToLowerInvariant();
            if (!string.Equals(digest, item.Value, StringComparison.Ordinal))
                throw new InvalidDataException($"已存在的工具包校验失败：{item.Key}");
        }
    }
}
