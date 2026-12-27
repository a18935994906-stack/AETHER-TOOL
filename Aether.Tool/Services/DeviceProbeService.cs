using Aether.Tool.Models;

namespace Aether.Tool.Services;

public sealed class DeviceProbeService
{
    private readonly ToolResolver _toolResolver;
    private readonly ProcessRunner _processRunner;

    public DeviceProbeService(ToolResolver toolResolver, ProcessRunner processRunner)
    {
        _toolResolver = toolResolver;
        _processRunner = processRunner;
    }

    public async Task<DeviceProbeSnapshot> ProbeAsync(CancellationToken cancellationToken = default)
    {
        var adbPath = await _toolResolver.ResolveVerifiedAsync("adb", cancellationToken);
        var fastbootPath = await _toolResolver.ResolveVerifiedAsync("fastboot", cancellationToken);

        var adbStatus = "工具未就绪：未找到通过校验的 ADB";
        var fastbootStatus = "工具未就绪：未找到通过校验的 Fastboot";
        var adbCount = 0;
        var fastbootCount = 0;
        var details = new List<string>();

        if (adbPath is not null)
        {
            var result = await _processRunner.RunAsync(
                adbPath, ["devices", "-l"], TimeSpan.FromSeconds(10), cancellationToken);
            if (result.TimedOut)
                adbStatus = "探测超时";
            else if (result.ExitCode != 0)
                adbStatus = "探测失败";
            else
            {
                adbCount = ParseAdbDeviceCount(result.StandardOutput);
                adbStatus = adbCount == 0 ? "已就绪：未检测到 ADB 设备" : $"已发现 {adbCount} 台 ADB 设备";
            }
            if (!string.IsNullOrWhiteSpace(result.StandardError))
                details.Add("ADB: " + result.StandardError.Trim());
        }

        if (fastbootPath is not null)
        {
            var result = await _processRunner.RunAsync(
                fastbootPath, ["devices"], TimeSpan.FromSeconds(10), cancellationToken);
            if (result.TimedOut)
                fastbootStatus = "探测超时";
            else if (result.ExitCode != 0)
                fastbootStatus = "探测失败";
            else
            {
                fastbootCount = ParseFastbootDeviceCount(result.StandardOutput);
                fastbootStatus = fastbootCount == 0
                    ? "已就绪：未检测到 Fastboot 设备"
                    : $"已发现 {fastbootCount} 台 Fastboot 设备";
            }
            if (!string.IsNullOrWhiteSpace(result.StandardError))
                details.Add("Fastboot: " + result.StandardError.Trim());
        }

        var summary = adbCount + fastbootCount == 0
            ? "尚未发现设备"
            : $"发现 {adbCount + fastbootCount} 个连接项（ADB {adbCount} / Fastboot {fastbootCount}）";

        return new DeviceProbeSnapshot(
            DateTimeOffset.Now,
            adbStatus,
            fastbootStatus,
            summary,
            adbCount,
            fastbootCount,
            details.Count == 0 ? "仅执行只读设备枚举；不会重启、刷写或修改设备。" : string.Join(Environment.NewLine, details));
    }

    private static int ParseAdbDeviceCount(string output) =>
        output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Skip(1)
            .Count(line => line.Contains("\tdevice", StringComparison.Ordinal) ||
                           line.TrimEnd().EndsWith(" device", StringComparison.Ordinal));

    private static int ParseFastbootDeviceCount(string output) =>
        output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Count(line => line.Contains('\t') || line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2);
}
