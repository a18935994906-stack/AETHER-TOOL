using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace Aether.Tool.Services;

public sealed class ToolResolver
{
    private readonly string _baseDirectory = AppContext.BaseDirectory;

    public async Task<string?> ResolveVerifiedAsync(string toolId, CancellationToken cancellationToken = default)
    {
        var manifestPath = Path.Combine(_baseDirectory, "Assets", "Tools", "tool-manifest.json");
        if (!File.Exists(manifestPath))
            return null;

        try
        {
            await using var stream = File.OpenRead(manifestPath);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (!document.RootElement.TryGetProperty("tools", out var tools) ||
                !tools.TryGetProperty(toolId, out var entry))
                return null;

            var relativePath = entry.GetProperty("path").GetString();
            var expectedHash = entry.GetProperty("sha256").GetString();
            if (string.IsNullOrWhiteSpace(relativePath) ||
                string.IsNullOrWhiteSpace(expectedHash) ||
                expectedHash.Length != 64 ||
                !expectedHash.All(Uri.IsHexDigit))
                return null;

            var root = Path.GetFullPath(_baseDirectory);
            var candidate = Path.GetFullPath(Path.Combine(root, relativePath));
            var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
                ? root
                : root + Path.DirectorySeparatorChar;

            if (!candidate.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(candidate))
                return null;

            await using var file = File.OpenRead(candidate);
            var actualHash = Convert.ToHexString(
                await SHA256.HashDataAsync(file, cancellationToken)).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(expectedHash),
                Convert.FromHexString(actualHash))
                ? candidate
                : null;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (FormatException) { return null; }
    }
}
