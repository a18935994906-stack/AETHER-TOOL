using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;

namespace Aether.Tool.Services;

public sealed class ToolResolver : IToolResolver
{
    private readonly string _baseDirectory;

    public ToolResolver(string? baseDirectory = null)
    {
        var directory = string.IsNullOrWhiteSpace(baseDirectory)
            ? AppContext.BaseDirectory
            : baseDirectory;
        _baseDirectory = Path.GetFullPath(directory);
    }

    public async Task<string?> ResolveVerifiedAsync(
        string toolId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(toolId))
            return null;

        var manifestPath = Path.Combine(
            _baseDirectory, "Assets", "Tools", "tool-manifest.json");

        if (!File.Exists(manifestPath))
            return null;

        try
        {
            await using var stream = File.OpenRead(manifestPath);
            using var document = await JsonDocument.ParseAsync(
                stream, cancellationToken: cancellationToken);

            var rootElement = document.RootElement;
            if (rootElement.ValueKind != JsonValueKind.Object ||
                !rootElement.TryGetProperty("tools", out var tools) ||
                tools.ValueKind != JsonValueKind.Object ||
                !tools.TryGetProperty(toolId, out var entry) ||
                entry.ValueKind != JsonValueKind.Object ||
                !entry.TryGetProperty("path", out var pathElement) ||
                pathElement.ValueKind != JsonValueKind.String ||
                !entry.TryGetProperty("sha256", out var hashElement) ||
                hashElement.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var relativePath = pathElement.GetString();
            var expectedHash = hashElement.GetString();

            if (string.IsNullOrWhiteSpace(relativePath) ||
                Path.IsPathRooted(relativePath) ||
                string.IsNullOrWhiteSpace(expectedHash) ||
                expectedHash.Length != 64 ||
                !expectedHash.All(Uri.IsHexDigit))
            {
                return null;
            }

            var root = Path.GetFullPath(_baseDirectory);
            var candidate = Path.GetFullPath(Path.Combine(root, relativePath));
            var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
                ? root
                : root + Path.DirectorySeparatorChar;

            if (!candidate.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(candidate))
            {
                return null;
            }

            await using var file = File.OpenRead(candidate);
            var actualHash = await SHA256.HashDataAsync(file, cancellationToken);
            var expectedHashBytes = Convert.FromHexString(expectedHash);

            return CryptographicOperations.FixedTimeEquals(
                expectedHashBytes, actualHash)
                ? candidate
                : null;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (FormatException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (SecurityException) { return null; }
    }
}
