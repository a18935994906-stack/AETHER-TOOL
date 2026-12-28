using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Aether.Tool.Models;

namespace Aether.Tool.Services;

public sealed class DeviceProbeService
{
    private readonly IToolResolver _toolResolver;
    private readonly IProcessRunner _processRunner;

    public DeviceProbeService(IToolResolver toolResolver, IProcessRunner processRunner)
    {
        _toolResolver = toolResolver;
        _processRunner = processRunner;
    }

    public async Task<DeviceProbeSnapshot> ProbeAsync(
        CancellationToken cancellationToken = default)
    {
        var adbPath = await _toolResolver.ResolveVerifiedAsync("adb", cancellationToken);
        var fastbootPath = await _toolResolver.ResolveVerifiedAsync("fastboot", cancellationToken);

        int? adbCount = null;
        int? fastbootCount = null;
        var adbStatus = "工具未就绪：未找到通过校验的 ADB";
        var fastbootStatus = "工具未就绪：未找到通过校验的 Fastboot";
        var details = new List<string>();

        if (adbPath is null)
        {
            details.Add("ADB：未执行扫描（工具缺失、清单无效或完整性校验未通过）。");
        }
        else
        {
            int? adbServerPort = null;
            try
            {
                // Use an isolated localhost ADB server instead of attaching to a possibly
                // pre-existing user server. The child process receives ADB_MDNS=0.
                adbServerPort = GetAvailableLoopbackPort();
                var portArgument = adbServerPort.Value.ToString(CultureInfo.InvariantCulture);
                var result = await _processRunner.RunAsync(
                    adbPath, ["-P", portArgument, "devices", "-l"],
                    TimeSpan.FromSeconds(10), cancellationToken);

                if (result.TimedOut)
                {
                    adbStatus = "探测超时";
                    details.Add("ADB：命令执行超时。");
                }
                else if (result.ExitCode != 0)
                {
                    adbStatus = $"探测失败（退出码 {result.ExitCode}）";
                    details.Add(FormatFailure("ADB", result));
                }
                else
                {
                    adbCount = DeviceOutputParser.CountAuthorizedAdbDevices(result.StandardOutput);
                    var unauthorized = DeviceOutputParser.CountAdbDevicesInState(
                        result.StandardOutput, "unauthorized");
                    var offline = DeviceOutputParser.CountAdbDevicesInState(
                        result.StandardOutput, "offline");

                    adbStatus = adbCount > 0
                        ? $"已发现 {adbCount} 台已授权 ADB 设备"
                        : unauthorized > 0
                            ? $"检测到 {unauthorized} 台设备等待 USB 调试授权"
                            : offline > 0
                                ? $"检测到 {offline} 台离线 ADB 设备"
                                : "扫描完成：未发现可用 ADB 设备";
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (IsToolLaunchException(ex))
            {
                adbStatus = "ADB 启动失败";
                details.Add($"ADB：无法启动工具（{ex.GetType().Name}: {ex.Message}）。");
            }
            finally
            {
                if (adbServerPort is int port)
                {
                    try
                    {
                        var cleanup = await _processRunner.RunAsync(
                            adbPath,
                            ["-P", port.ToString(CultureInfo.InvariantCulture), "kill-server"],
                            TimeSpan.FromSeconds(5),
                            CancellationToken.None);
                        if (cleanup.TimedOut || cleanup.ExitCode != 0)
                            details.Add("ADB：本次探测使用的本机临时服务未能确认关闭。");
                    }
                    catch (Exception ex) when (IsToolLaunchException(ex))
                    {
                        details.Add($"ADB：关闭本机临时服务失败（{ex.GetType().Name}）。");
                    }
                }
            }
        }

        if (fastbootPath is null)
        {
            details.Add("Fastboot：未执行扫描（工具缺失、清单无效或完整性校验未通过）。");
        }
        else
        {
            try
            {
                var result = await _processRunner.RunAsync(
                    fastbootPath, ["devices"], TimeSpan.FromSeconds(10), cancellationToken);

                if (result.TimedOut)
                {
                    fastbootStatus = "探测超时";
                    details.Add("Fastboot：命令执行超时。");
                }
                else if (result.ExitCode != 0)
                {
                    fastbootStatus = $"探测失败（退出码 {result.ExitCode}）";
                    details.Add(FormatFailure("Fastboot", result));
                }
                else
                {
                    fastbootCount = DeviceOutputParser.CountFastbootDevices(result.StandardOutput);
                    fastbootStatus = fastbootCount > 0
                        ? $"已发现 {fastbootCount} 台 Fastboot 设备"
                        : "扫描完成：未发现 Fastboot 设备";
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (IsToolLaunchException(ex))
            {
                fastbootStatus = "Fastboot 启动失败";
                details.Add($"Fastboot：无法启动工具（{ex.GetType().Name}: {ex.Message}）。");
            }
        }

        var summary = (adbCount, fastbootCount) switch
        {
            (null, null) => "扫描未执行或未完成：请查看 ADB / Fastboot 工具状态",
            (null, not null) => $"仅完成 Fastboot 扫描：发现 {fastbootCount} 台设备；ADB 未完成",
            (not null, null) => $"仅完成 ADB 扫描：发现 {adbCount} 台已授权设备；Fastboot 未完成",
            _ when adbCount.Value + fastbootCount.Value == 0 =>
                "扫描完成：未发现已授权 ADB / Fastboot 设备",
            _ => $"扫描完成：发现 {adbCount.Value + fastbootCount.Value} 个连接项（ADB {adbCount} / Fastboot {fastbootCount}）"
        };

        var detail = details.Count == 0
            ? "ADB 与 Fastboot 均已通过完整性校验并完成只读设备枚举。"
            : string.Join(Environment.NewLine, details);

        return new DeviceProbeSnapshot(
            DateTimeOffset.Now,
            adbStatus,
            fastbootStatus,
            summary,
            adbCount,
            fastbootCount,
            detail);
    }

    private static int GetAvailableLoopbackPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    private static bool IsToolLaunchException(Exception exception) =>
        exception is Win32Exception or IOException or SocketException or UnauthorizedAccessException
            or InvalidOperationException or System.Security.SecurityException;

    private static string FormatFailure(string toolName, ProcessExecutionResult result)
    {
        var output = string.Join(
            Environment.NewLine,
            new[] { result.StandardError.Trim(), result.StandardOutput.Trim() }
                .Where(value => !string.IsNullOrWhiteSpace(value)));

        return string.IsNullOrWhiteSpace(output)
            ? $"{toolName}：进程退出码 {result.ExitCode}，没有提供错误输出。"
            : $"{toolName}：进程退出码 {result.ExitCode}。{Environment.NewLine}{output}";
    }
}
