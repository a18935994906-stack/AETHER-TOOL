using System.IO;

namespace Aether.Tool.Services;

public sealed record EdlProbeResult(
    string Status,
    string Detail,
    bool ToolAvailable,
    bool CommandSucceeded);

public sealed class EdlProbeService
{
    private readonly IToolResolver _toolResolver;
    private readonly IProcessRunner _processRunner;

    public EdlProbeService(IToolResolver toolResolver, IProcessRunner processRunner)
    {
        _toolResolver = toolResolver;
        _processRunner = processRunner;
    }

    public async Task<EdlProbeResult> ProbeAsync(CancellationToken cancellationToken = default)
    {
        var qdlPath = await _toolResolver.ResolveVerifiedAsync("qdl", cancellationToken);
        if (qdlPath is null)
            return new EdlProbeResult(
                "QDL 工具未就绪",
                "未找到通过 SHA-256 校验的内置 QDL 主机工具；没有执行任何 EDL 命令。",
                ToolAvailable: false,
                CommandSucceeded: false);

        try
        {
            // Device discovery only. No programmer, XML, partition or write command is accepted here.
            var result = await _processRunner.RunAsync(
                qdlPath, ["list"], TimeSpan.FromSeconds(12), cancellationToken);

            if (result.TimedOut)
                return new EdlProbeResult(
                    "9008 探测超时",
                    "QDL 设备枚举超过 12 秒，已终止本次探测进程。",
                    ToolAvailable: true,
                    CommandSucceeded: false);

            var output = string.Join(
                Environment.NewLine,
                new[] { result.StandardOutput.Trim(), result.StandardError.Trim() }
                    .Where(value => !string.IsNullOrWhiteSpace(value)));

            if (result.ExitCode != 0)
                return new EdlProbeResult(
                    $"QDL 探测失败（退出码 {result.ExitCode}）",
                    string.IsNullOrWhiteSpace(output)
                        ? "QDL 未返回错误详情。请检查用户自行安装的 Qualcomm 驱动及设备连接。"
                        : output,
                    ToolAvailable: true,
                    CommandSucceeded: false);

            return new EdlProbeResult(
                string.IsNullOrWhiteSpace(output)
                    ? "QDL 枚举完成，未返回设备信息"
                    : "QDL 枚举完成（请查看详情）",
                string.IsNullOrWhiteSpace(output)
                    ? "当前没有可显示的 EDL 设备信息。"
                    : output,
                ToolAvailable: true,
                CommandSucceeded: true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is System.ComponentModel.Win32Exception
                or IOException
                or UnauthorizedAccessException
                or InvalidOperationException
                or System.Security.SecurityException)
        {
            return new EdlProbeResult(
                "QDL 启动失败",
                $"无法启动内置 QDL（{ex.GetType().Name}: {ex.Message}）。",
                ToolAvailable: true,
                CommandSucceeded: false);
        }
    }
}
