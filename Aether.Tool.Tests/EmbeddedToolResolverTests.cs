using System.Reflection;
using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class EmbeddedToolResolverTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "AetherEmbeddedToolTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task ResolveVerifiedAsync_ExtractsEmbeddedResourceAndVerifiesHash()
    {
        var resolver = new EmbeddedToolResolver(
            _root,
            Assembly.GetExecutingAssembly(),
            "Aether.Tests.EmbeddedToolchain.manifest.json");

        var path = await resolver.ResolveVerifiedAsync("adb");

        Assert.NotNull(path);
        Assert.True(File.Exists(path));
        Assert.Equal(
            "AETHER-EMBEDDED-TEST-RESOURCE",
            await File.ReadAllTextAsync(path!));
        Assert.StartsWith(Path.Combine(_root, "embedded", "adb"), path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolveVerifiedAsync_ReturnsNullForUnknownTool()
    {
        var resolver = new EmbeddedToolResolver(
            _root,
            Assembly.GetExecutingAssembly(),
            "Aether.Tests.EmbeddedToolchain.manifest.json");

        Assert.Null(await resolver.ResolveVerifiedAsync("qdl"));
    }

    [Fact]
    public async Task ResolveVerifiedAsync_ReturnsNullWhenManifestResourceIsMissing()
    {
        var resolver = new EmbeddedToolResolver(
            _root,
            Assembly.GetExecutingAssembly(),
            "Aether.Tests.EmbeddedToolchain.missing.json");

        Assert.Null(await resolver.ResolveVerifiedAsync("adb"));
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
