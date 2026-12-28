using System.Security.Cryptography;
using System.Text.Json;
using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class ToolResolverTests
{
    [Fact]
    public async Task ResolveVerifiedAsync_RejectsEmptyHash()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteToolAsync();
        await fixture.WriteManifestAsync("tools/adb.exe", "");

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_RejectsMalformedHash()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteToolAsync();
        await fixture.WriteManifestAsync("tools/adb.exe", new string('z', 64));

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_RejectsHashMismatch()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteToolAsync();
        await fixture.WriteManifestAsync("tools/adb.exe", new string('0', 64));

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_AcceptsMatchingHash()
    {
        using var fixture = new ResolverFixture();
        var bytes = await fixture.WriteToolAsync();
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        await fixture.WriteManifestAsync("tools/adb.exe", hash);

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Equal(Path.GetFullPath(fixture.ToolPath), result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_RejectsPathOutsideApplicationDirectory()
    {
        using var fixture = new ResolverFixture();
        var outsideDirectory = Path.Combine(
            Path.GetDirectoryName(fixture.Root)!, "outside-tools");
        Directory.CreateDirectory(outsideDirectory);
        var outsideTool = Path.Combine(outsideDirectory, "adb.exe");
        var bytes = new byte[] { 9, 8, 7, 6, 5 };
        await File.WriteAllBytesAsync(outsideTool, bytes);
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        await fixture.WriteManifestAsync("../outside-tools/adb.exe", hash);

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_ReturnsNullForMalformedManifest()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteRawManifestAsync("{ invalid json");

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_ReturnsNullForWrongManifestValueTypes()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteRawManifestAsync(
            """{"tools":{"adb":{"path":42,"sha256":false}}}""");

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("adb");

        Assert.Null(result);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_ReturnsNullForUnknownTool()
    {
        using var fixture = new ResolverFixture();
        await fixture.WriteToolAsync();
        await fixture.WriteManifestAsync("tools/adb.exe", new string('0', 64));

        var result = await new ToolResolver(fixture.Root)
            .ResolveVerifiedAsync("fastboot");

        Assert.Null(result);
    }

    private sealed class ResolverFixture : IDisposable
    {
        public ResolverFixture()
        {
            Root = Path.Combine(
                Path.GetTempPath(), "AetherToolResolverTests", Guid.NewGuid().ToString("N"));
            ToolPath = Path.Combine(Root, "tools", "adb.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(ToolPath)!);
            Directory.CreateDirectory(Path.Combine(Root, "Assets", "Tools"));
        }

        public string Root { get; }
        public string ToolPath { get; }

        public async Task<byte[]> WriteToolAsync()
        {
            var bytes = new byte[] { 1, 3, 3, 7, 2, 4, 6, 8 };
            await File.WriteAllBytesAsync(ToolPath, bytes);
            return bytes;
        }

        public Task WriteManifestAsync(string relativePath, string sha256)
        {
            var manifest = JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                tools = new
                {
                    adb = new { path = relativePath, sha256 }
                }
            });
            return WriteRawManifestAsync(manifest);
        }

        public Task WriteRawManifestAsync(string content)
        {
            var path = Path.Combine(Root, "Assets", "Tools", "tool-manifest.json");
            return File.WriteAllTextAsync(path, content);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Root))
                    Directory.Delete(Root, recursive: true);

                var outsideDirectory = Path.Combine(
                    Path.GetDirectoryName(Root)!, "outside-tools");
                if (Directory.Exists(outsideDirectory))
                    Directory.Delete(outsideDirectory, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
