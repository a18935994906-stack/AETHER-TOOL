using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class ToolPackageManagerTests
{
    [Fact]
    public async Task ImportFromDirectoryAsync_StagesOnlyToolsDllsAndNoticesWithHashes()
    {
        using var fixture = new ImportFixture();
        await fixture.CreateSourcePackageAsync();

        var result = await new ToolPackageManager(fixture.AppDataRoot)
            .ImportFromDirectoryAsync(fixture.SourceDirectory);

        Assert.Equal("37.0.3", result.PackageVersion);
        Assert.Equal(6, result.ImportedFileCount);
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "adb.exe")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "fastboot.exe")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "AdbWinApi.dll")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "AdbWinUsbApi.dll")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "NOTICE.txt")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "source.properties")));
        Assert.False(File.Exists(Path.Combine(result.DestinationDirectory, "sqlite3.exe")));
        Assert.False(File.Exists(Path.Combine(result.DestinationDirectory, "WINUSB.DLL")));

        var resolver = new ToolResolver(fixture.AppDataRoot);
        Assert.Equal(
            Path.Combine(result.DestinationDirectory, "adb.exe"),
            await resolver.ResolveVerifiedAsync("adb"));
        Assert.Equal(
            Path.Combine(result.DestinationDirectory, "fastboot.exe"),
            await resolver.ResolveVerifiedAsync("fastboot"));

        using var manifest = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
        Assert.Equal("user-provided", manifest.RootElement.GetProperty("importMode").GetString());
        Assert.Equal("37.0.3", manifest.RootElement.GetProperty("sourcePackageVersion").GetString());

        var adbHash = manifest.RootElement.GetProperty("tools").GetProperty("adb").GetProperty("sha256").GetString();
        var actualAdbHash = Convert.ToHexString(SHA256.HashData(
            await File.ReadAllBytesAsync(Path.Combine(result.DestinationDirectory, "adb.exe")))).ToLowerInvariant();
        Assert.Equal(actualAdbHash, adbHash);
    }

    [Fact]
    public async Task ImportFromDirectoryAsync_RejectsMissingFastbootWithoutReplacingManifest()
    {
        using var fixture = new ImportFixture();
        Directory.CreateDirectory(fixture.SourceDirectory);
        await File.WriteAllBytesAsync(Path.Combine(fixture.SourceDirectory, "adb.exe"), [1, 2, 3]);

        var manager = new ToolPackageManager(fixture.AppDataRoot);
        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            manager.ImportFromDirectoryAsync(fixture.SourceDirectory));

        Assert.False(File.Exists(Path.Combine(
            fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
    }

    [Fact]
    public async Task ImportFromDirectoryAsync_IsDeterministicForIdenticalPayloads()
    {
        using var fixture = new ImportFixture();
        await fixture.CreateSourcePackageAsync();

        var manager = new ToolPackageManager(fixture.AppDataRoot);
        var first = await manager.ImportFromDirectoryAsync(fixture.SourceDirectory);
        var second = await manager.ImportFromDirectoryAsync(fixture.SourceDirectory);

        Assert.Equal(first.PackageFingerprint, second.PackageFingerprint);
        Assert.Equal(first.DestinationDirectory, second.DestinationDirectory);
    }

    [Fact]
    public async Task ImportFromZipAsync_StagesOnlyPlatformToolsPayloadWithHashes()
    {
        using var fixture = new ImportFixture();
        var archivePath = Path.Combine(fixture.Root, "platform-tools.zip");
        await CreateZipAsync(archivePath,
            ("platform-tools/adb.exe", new byte[] { 1, 2, 3, 4 }),
            ("platform-tools/fastboot.exe", new byte[] { 5, 6, 7, 8 }),
            ("platform-tools/AdbWinApi.dll", new byte[] { 9, 10 }),
            ("platform-tools/AdbWinUsbApi.dll", new byte[] { 11, 12 }),
            ("platform-tools/WINUSB.DLL", new byte[] { 13, 14 }),
            ("platform-tools/sqlite3.exe", new byte[] { 15, 16 }),
            ("platform-tools/NOTICE.txt", new byte[] { 17, 18 }),
            ("platform-tools/source.properties", System.Text.Encoding.UTF8.GetBytes("Pkg.Revision=37.0.3\n")));

        var result = await new ToolPackageManager(fixture.AppDataRoot).ImportFromZipAsync(archivePath);

        Assert.Equal("37.0.3", result.PackageVersion);
        Assert.Equal(6, result.ImportedFileCount);
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "adb.exe")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "fastboot.exe")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "AdbWinApi.dll")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "AdbWinUsbApi.dll")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "NOTICE.txt")));
        Assert.True(File.Exists(Path.Combine(result.DestinationDirectory, "source.properties")));
        Assert.False(File.Exists(Path.Combine(result.DestinationDirectory, "sqlite3.exe")));
        Assert.False(File.Exists(Path.Combine(result.DestinationDirectory, "WINUSB.DLL")));
        Assert.True(File.Exists(Path.Combine(fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
    }

    [Fact]
    public async Task ImportFromZipAsync_RejectsPathTraversal()
    {
        using var fixture = new ImportFixture();
        var archivePath = Path.Combine(fixture.Root, "traversal.zip");
        await CreateZipAsync(archivePath,
            ("platform-tools/adb.exe", new byte[] { 1 }),
            ("platform-tools/fastboot.exe", new byte[] { 2 }),
            ("platform-tools/../../outside.txt", new byte[] { 3 }));

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new ToolPackageManager(fixture.AppDataRoot).ImportFromZipAsync(archivePath));

        Assert.False(File.Exists(Path.Combine(fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
    }

    [Fact]
    public async Task ImportFromZipAsync_RejectsCaseInsensitiveDuplicateEntries()
    {
        using var fixture = new ImportFixture();
        var archivePath = Path.Combine(fixture.Root, "duplicate.zip");
        await CreateZipAsync(archivePath,
            ("platform-tools/adb.exe", new byte[] { 1 }),
            ("platform-tools/ADB.EXE", new byte[] { 2 }),
            ("platform-tools/fastboot.exe", new byte[] { 3 }));

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new ToolPackageManager(fixture.AppDataRoot).ImportFromZipAsync(archivePath));

        Assert.False(File.Exists(Path.Combine(fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
    }

    [Fact]
    public async Task ImportFromZipAsync_RejectsArchiveWithoutFastboot()
    {
        using var fixture = new ImportFixture();
        var archivePath = Path.Combine(fixture.Root, "incomplete.zip");
        await CreateZipAsync(archivePath,
            ("platform-tools/adb.exe", new byte[] { 1 }));

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            new ToolPackageManager(fixture.AppDataRoot).ImportFromZipAsync(archivePath));

        Assert.False(File.Exists(Path.Combine(fixture.AppDataRoot, "Assets", "Tools", "tool-manifest.json")));
    }

    private static async Task CreateZipAsync(
        string archivePath,
        params (string EntryName, byte[] Content)[] entries)
    {
        var archiveDirectory = Path.GetDirectoryName(archivePath)
            ?? throw new ArgumentException("Archive path must have a parent directory.", nameof(archivePath));
        Directory.CreateDirectory(archiveDirectory);
        await using var archiveStream = new FileStream(archivePath, FileMode.CreateNew, FileAccess.Write);
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: false);

        foreach (var item in entries)
        {
            var entry = archive.CreateEntry(item.EntryName);
            await using var entryStream = entry.Open();
            await entryStream.WriteAsync(item.Content.AsMemory());
        }
    }

    private sealed class ImportFixture : IDisposable
    {
        private readonly string _root = Path.Combine(
            Path.GetTempPath(), "AetherToolImportTests", Guid.NewGuid().ToString("N"));

        public string AppDataRoot => Path.Combine(_root, "appdata");
        public string Root => _root;
        public string SourceDirectory => Path.Combine(_root, "platform-tools");

        public async Task CreateSourcePackageAsync()
        {
            Directory.CreateDirectory(SourceDirectory);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "adb.exe"), [1, 2, 3, 4]);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "fastboot.exe"), [5, 6, 7, 8]);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "AdbWinApi.dll"), [9, 10]);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "AdbWinUsbApi.dll"), [11, 12]);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "WINUSB.DLL"), [13, 14]);
            await File.WriteAllBytesAsync(Path.Combine(SourceDirectory, "sqlite3.exe"), [15, 16]);
            await File.WriteAllTextAsync(Path.Combine(SourceDirectory, "NOTICE.txt"), "Test notice.");
            await File.WriteAllTextAsync(
                Path.Combine(SourceDirectory, "source.properties"),
                "Pkg.Revision=37.0.3\n");
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_root))
                    Directory.Delete(_root, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
