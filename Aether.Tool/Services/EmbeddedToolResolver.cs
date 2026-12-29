using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Aether.Tool.Services;

public sealed class EmbeddedToolResolver : IToolResolver
{
    private const string DefaultManifestResourceName = "Aether.Toolchain.manifest.json";
    private readonly Assembly _assembly;
    private readonly string _rootDirectory;
    private readonly string _manifestResourceName;

    public EmbeddedToolResolver(
        string? rootDirectory = null,
        Assembly? assembly = null,
        string manifestResourceName = DefaultManifestResourceName)
    {
        _assembly = assembly ?? Assembly.GetExecutingAssembly();
        _rootDirectory = Path.GetFullPath(rootDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AETHER TOOL", "runtime"));
        _manifestResourceName = manifestResourceName;
    }

    public async Task<string?> ResolveVerifiedAsync(
        string toolId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(toolId)
            || toolId.Length > 32
            || !toolId.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
            return null;

        try
        {
            await using var manifestStream = _assembly.GetManifestResourceStream(_manifestResourceName);
            if (manifestStream is null)
                return null;

            const string manifestFileName = "manifest.json";
            if (!_manifestResourceName.EndsWith(manifestFileName, StringComparison.Ordinal))
                return null;
            var resourcePrefix = _manifestResourceName[..^manifestFileName.Length];
            if (string.IsNullOrEmpty(resourcePrefix))
                return null;

            using var document = await JsonDocument.ParseAsync(
                manifestStream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("schemaVersion", out var schema)
                || schema.GetInt32() != 1
                || !root.TryGetProperty("tools", out var tools)
                || tools.ValueKind != JsonValueKind.Object
                || !tools.TryGetProperty(toolId, out var tool)
                || tool.ValueKind != JsonValueKind.Object
                || !tool.TryGetProperty("executable", out var executableElement)
                || executableElement.ValueKind != JsonValueKind.String
                || !tool.TryGetProperty("files", out var filesElement)
                || filesElement.ValueKind != JsonValueKind.Array)
                return null;

            var executableName = executableElement.GetString();
            if (!IsSafeLeafName(executableName))
                return null;

            var files = new List<EmbeddedFile>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var executableFound = false;

            foreach (var entry in filesElement.EnumerateArray())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (entry.ValueKind != JsonValueKind.Object
                    || !entry.TryGetProperty("name", out var nameElement)
                    || nameElement.ValueKind != JsonValueKind.String
                    || !entry.TryGetProperty("resource", out var resourceElement)
                    || resourceElement.ValueKind != JsonValueKind.String
                    || !entry.TryGetProperty("sha256", out var hashElement)
                    || hashElement.ValueKind != JsonValueKind.String)
                    return null;

                var name = nameElement.GetString();
                var resource = resourceElement.GetString();
                var hash = hashElement.GetString();

                if (!IsSafeLeafName(name)
                    || string.IsNullOrWhiteSpace(resource)
                    || !resource.StartsWith(resourcePrefix, StringComparison.Ordinal)
                    || resource.Length == resourcePrefix.Length
                    || string.IsNullOrWhiteSpace(hash)
                    || hash.Length != 64
                    || !hash.All(Uri.IsHexDigit)
                    || !seenNames.Add(name!))
                    return null;

                executableFound |= string.Equals(name, executableName, StringComparison.OrdinalIgnoreCase);
                files.Add(new EmbeddedFile(name!, resource!, Convert.FromHexString(hash)));
            }

            if (!executableFound || files.Count == 0 || files.Count > 64)
                return null;

            var fingerprintInput = string.Join(
                "\n",
                files.OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(file => $"{file.Name.ToLowerInvariant()}|{Convert.ToHexString(file.Sha256).ToLowerInvariant()}"));
            var fingerprint = Convert.ToHexString(
                SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fingerprintInput))).ToLowerInvariant();
            var toolDirectory = Path.Combine(_rootDirectory, "embedded", toolId, fingerprint);
            var stagingDirectory = toolDirectory + ".staging-" + Guid.NewGuid().ToString("N");

            if (Directory.Exists(toolDirectory))
            {
                var existingPackageValid = true;
                foreach (var file in files)
                {
                    var existingPath = Path.Combine(toolDirectory, file.Name);
                    if (!File.Exists(existingPath))
                    {
                        existingPackageValid = false;
                        break;
                    }

                    await using var existingStream = File.OpenRead(existingPath);
                    var existingHash = await SHA256.HashDataAsync(existingStream, cancellationToken);
                    if (!CryptographicOperations.FixedTimeEquals(existingHash, file.Sha256))
                    {
                        existingPackageValid = false;
                        break;
                    }
                }

                var existingExecutable = Path.Combine(toolDirectory, executableName!);
                if (existingPackageValid && File.Exists(existingExecutable))
                    return existingExecutable;

                Directory.Delete(toolDirectory, recursive: true);
            }

            Directory.CreateDirectory(stagingDirectory);

            try
            {
                long totalExtractedBytes = 0;
                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await using var resourceStream = _assembly.GetManifestResourceStream(file.ResourceName);
                    if (resourceStream is null)
                        throw new InvalidDataException($"内嵌工具资源缺失：{file.ResourceName}");

                    var destination = Path.Combine(stagingDirectory, file.Name);
                    await using var output = new FileStream(
                        destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                        81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer = new byte[81920];
                    long copiedBytes = 0;

                    while (true)
                    {
                        var read = await resourceStream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                        if (read == 0)
                            break;

                        copiedBytes += read;
                        totalExtractedBytes += read;
                        if (copiedBytes > 256L * 1024 * 1024 || totalExtractedBytes > 512L * 1024 * 1024)
                            throw new InvalidDataException("内嵌工具资源超过解包安全上限。");

                        hash.AppendData(buffer, 0, read);
                        await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    }

                    var actualHash = hash.GetHashAndReset();
                    if (!CryptographicOperations.FixedTimeEquals(actualHash, file.Sha256))
                        throw new InvalidDataException($"内嵌工具资源 SHA-256 校验失败：{file.Name}");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(toolDirectory)!);
                if (Directory.Exists(toolDirectory))
                {
                    Directory.Delete(stagingDirectory, recursive: true);
                }
                else
                {
                    Directory.Move(stagingDirectory, toolDirectory);
                }
            }
            finally
            {
                if (Directory.Exists(stagingDirectory))
                    Directory.Delete(stagingDirectory, recursive: true);
            }

            var executablePath = Path.Combine(toolDirectory, executableName!);
            return File.Exists(executablePath) ? executablePath : null;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (ArgumentException) { return null; }
        catch (FormatException) { return null; }
    }

    private static bool IsSafeLeafName(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && !Path.IsPathRooted(value)
        && string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal)
        && value is not "." and not ".."
        && !value.Contains(':')
        && !value.Contains(Path.DirectorySeparatorChar)
        && !value.Contains(Path.AltDirectorySeparatorChar);

    private sealed record EmbeddedFile(string Name, string ResourceName, byte[] Sha256);
}
