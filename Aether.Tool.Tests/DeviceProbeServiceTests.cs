using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class DeviceProbeServiceTests
{
    [Fact]
    public async Task ProbeAsync_LeavesCountsUnknownWhenNeitherToolIsAvailable()
    {
        var resolver = new FakeToolResolver();
        var runner = new FakeProcessRunner();
        var service = new DeviceProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.Null(result.AdbDeviceCount);
        Assert.Null(result.FastbootDeviceCount);
        Assert.Contains("扫描未执行", result.DeviceSummary);
        Assert.Contains("ADB", result.Detail);
        Assert.Contains("Fastboot", result.Detail);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public async Task ProbeAsync_ReportsAuthorizedDeviceAndMissingFastbootSeparately()
    {
        var resolver = new FakeToolResolver(("adb", "tools/adb.exe"));
        var runner = new FakeProcessRunner(("tools/adb.exe",
            new ProcessExecutionResult(
                0,
                "List of devices attached\nABC123 device product:test\n",
                "",
                false)));
        var service = new DeviceProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.Equal(1, result.AdbDeviceCount);
        Assert.Null(result.FastbootDeviceCount);
        Assert.Contains("1 台已授权", result.AdbStatus);
        Assert.Contains("未完成", result.DeviceSummary);
        Assert.Equal(2, runner.Calls.Count);
        Assert.Equal(new[] { "-P", runner.Calls[0].Arguments[1], "devices", "-l" }, runner.Calls[0].Arguments);
        Assert.Contains("kill-server", runner.Calls[1].Arguments);
        Assert.True(int.TryParse(runner.Calls[0].Arguments[1], out var adbPort));
        Assert.InRange(adbPort, 1, 65535);
    }

    [Fact]
    public async Task ProbeAsync_ReportsUnauthorizedAdbDeviceInsteadOfNoDevice()
    {
        var resolver = new FakeToolResolver(("adb", "tools/adb.exe"));
        var runner = new FakeProcessRunner(("tools/adb.exe",
            new ProcessExecutionResult(
                0,
                "List of devices attached\nABC123 unauthorized usb:1-2\n",
                "",
                false)));
        var service = new DeviceProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.Equal(0, result.AdbDeviceCount);
        Assert.Contains("等待 USB 调试授权", result.AdbStatus);
    }

    [Fact]
    public async Task ProbeAsync_ContinuesFastbootScanWhenAdbLaunchFails()
    {
        var resolver = new FakeToolResolver(
            ("adb", "tools/adb.exe"),
            ("fastboot", "tools/fastboot.exe"));
        var runner = new FakeProcessRunner(
            ("tools/adb.exe", new InvalidOperationException("missing runtime dependency")),
            ("tools/fastboot.exe",
                new ProcessExecutionResult(0, "SERIAL fastboot\n", "", false)));
        var service = new DeviceProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.Null(result.AdbDeviceCount);
        Assert.Equal(1, result.FastbootDeviceCount);
        Assert.Equal("ADB 启动失败", result.AdbStatus);
        Assert.Contains("已发现 1 台", result.FastbootStatus);
        Assert.Equal(3, runner.Calls.Count);
        Assert.Contains("kill-server", runner.Calls[1].Arguments);
        Assert.Contains("devices", runner.Calls[0].Arguments);
        Assert.Equal(new[] { "devices" }, runner.Calls[2].Arguments);
    }

    private sealed class FakeToolResolver(params (string Id, string? Path)[] tools)
        : IToolResolver
    {
        private readonly Dictionary<string, string?> _tools =
            tools.ToDictionary(item => item.Id, item => item.Path);

        public Task<string?> ResolveVerifiedAsync(
            string toolId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_tools.GetValueOrDefault(toolId));
    }

    private sealed class FakeProcessRunner(params (string Path, object Result)[] results)
        : IProcessRunner
    {
        private readonly Queue<(string Path, object Result)> _results = new(results);

        public List<(string Path, IReadOnlyList<string> Arguments)> Calls { get; } = [];

        public Task<ProcessExecutionResult> RunAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((executablePath, arguments.ToArray()));

            if (arguments.Contains("kill-server", StringComparer.Ordinal))
                return Task.FromResult(new ProcessExecutionResult(0, "", "", false));

            if (_results.Count == 0)
                throw new InvalidOperationException("Unexpected process invocation.");

            var (expectedPath, result) = _results.Dequeue();
            Assert.Equal(expectedPath, executablePath);

            return result switch
            {
                ProcessExecutionResult execution => Task.FromResult(execution),
                Exception exception => Task.FromException<ProcessExecutionResult>(exception),
                _ => throw new InvalidOperationException("Unsupported fake result.")
            };
        }
    }
}
