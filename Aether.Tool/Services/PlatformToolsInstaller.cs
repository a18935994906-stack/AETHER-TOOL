using System.IO.Compression;
using System.Security.Cryptography;

namespace Aether.Tool.Services;

/// <summary>
/// Downloads the pinned official Google Platform-Tools archive on the user's
/// machine after the user accepts Google's SDK terms. No vendor binaries are
/// redistributed inside the AETHER TOOL release artifact.
/// </summary>
public sealed class PlatformToolsInstaller
{
    private const string ArchiveUrl =
        "https://dl.google.com/android/repository/platform-tools_r37.0.3-win.zip";
    private const string ExpectedSha1 =
        "7fea85bc18d0480bc81d3603952d666f49496e5a";
    private readonly ToolPackageManager _packageManager;
    private readonly HttpClient _httpClient;

    public PlatformToolsInstaller(ToolPackageManager packageManager, HttpClient? httpClient = null)
    {
        _packageManager = packageManager;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
    }

    public async Task<ToolPackageImportResult> DownloadAndInstallAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var stagingRoot = Path.Combine(Path.GetTempPath(), "AetherTool", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stagingRoot);
        var archivePath = Path.Combine(stagingRoot, "platform-tools.zip");
        var extractPath = Path.Combine(stagingRoot, "extracted");
        Directory.CreateDirectory(extractPath);

        try
        {
            using (var response = await _httpClient.GetAsync(
                       ArchiveUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength;
                await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var output = new FileStream(
                    archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                var buffer = new byte[81920];
                long received = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    received += read;
                    if (total is > 0)
                        progress?.Report(Math.Clamp((double)received / total.Value, 0, 1) * 70);
                }
            }

            await using (var archive = File.OpenRead(archivePath))
            {
                var hash = Convert.ToHexString(await SHA1.HashDataAsync(archive, cancellationToken))
                    .ToLowerInvariant();
                if (!CryptographicOperations.FixedTimeEquals(
                        Convert.FromHexString(hash), Convert.FromHexString(ExpectedSha1)))
                    throw new InvalidDataException(
                        "官方 Platform-Tools 压缩包 SHA-1 校验失败，已拒绝安装。");
            }

            using (var zip = ZipFile.OpenRead(archivePath))
            {
                foreach (var entry in zip.Entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var name = Path.GetFileName(entry.FullName);
                    if (string.IsNullOrEmpty(name) || entry.FullName.EndsWith('/') ||
                        !IsAllowedPayload(name))
                        continue;

                    var destination = Path.Combine(extractPath, name);
                    await using var source = entry.Open();
                    await using var target = new FileStream(
                        destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                        81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    await source.CopyToAsync(target, cancellationToken);
                }
            }

            progress?.Report(85);
            var result = await _packageManager.ImportFromDirectoryAsync(
                extractPath, cancellationToken);
            progress?.Report(100);
            return result;
        }
        finally
        {
            try
            {
                if (Directory.Exists(stagingRoot))
                    Directory.Delete(stagingRoot, recursive: true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsAllowedPayload(string name) =>
        name.Equals("adb.exe", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("fastboot.exe", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("source.properties", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("NOTICE", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("COPYING", StringComparison.OrdinalIgnoreCase) ||
        (name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
         !name.Equals("WINUSB.DLL", StringComparison.OrdinalIgnoreCase));
}
