using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;

namespace Aether.Tool.Services;

public sealed class PlatformToolsDownloader
{
    public const string Version = "37.0.3";
    public const string MirrorName = "腾讯云国内镜像";

    private static readonly Uri DownloadUri = new(
        "https://mirrors.cloud.tencent.com/AndroidSDK/platform-tools_r37.0.3-win.zip",
        UriKind.Absolute);

    private const long ArchiveLength = 8_188_601;
    private const string ExpectedSha256 =
        "89d108360a3bf2924d3bea837239edaccc22fd6ff5befd3787c4348a9fe4f09d";

    public async Task<ToolPackageImportResult> DownloadAndImportAsync(
        ToolPackageManager packageManager,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(packageManager);

        using var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(15)
        };
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromMinutes(2)
        };
        using var request = new HttpRequestMessage(HttpMethod.Get, DownloadUri);
        using var response = await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode != HttpStatusCode.OK)
            throw new HttpRequestException(
                $"{MirrorName}返回 HTTP {(int)response.StatusCode}，下载已停止。");

        if (response.Content.Headers.ContentLength != ArchiveLength)
            throw new InvalidDataException("国内镜像返回的工具包大小与固定版本清单不一致。");

        var temporaryDirectory = Path.Combine(
            Path.GetTempPath(), "AetherToolPlatformTools", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
        var archivePath = Path.Combine(temporaryDirectory, "platform-tools_r37.0.3-win.zip");

        try
        {
            await using (var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var archiveStream = new FileStream(
                             archivePath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[81920];
                long downloadedBytes = 0;
                while (true)
                {
                    var read = await responseStream.ReadAsync(buffer.AsMemory(), cancellationToken);
                    if (read == 0)
                        break;

                    downloadedBytes += read;
                    if (downloadedBytes > ArchiveLength)
                        throw new InvalidDataException("下载内容超出固定 Platform-Tools 包大小，已中止。");

                    await archiveStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }

                if (downloadedBytes != ArchiveLength)
                    throw new InvalidDataException("Platform-Tools 下载不完整，已停止导入。");
            }

            await using (var archiveStream = File.OpenRead(archivePath))
            {
                var actualSha256 = Convert.ToHexString(
                    await SHA256.HashDataAsync(archiveStream, cancellationToken)).ToLowerInvariant();
                if (!string.Equals(actualSha256, ExpectedSha256, StringComparison.Ordinal))
                    throw new CryptographicException("Platform-Tools SHA-256 校验失败，文件未导入。");
            }

            return await packageManager.ImportFromZipAsync(archivePath, cancellationToken);
        }
        finally
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);
            if (Directory.Exists(temporaryDirectory))
                Directory.Delete(temporaryDirectory);
        }
    }
}
