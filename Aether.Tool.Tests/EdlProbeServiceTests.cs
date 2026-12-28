using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class EdlProbeServiceTests
{
    [Fact]
    public async Task ProbeAsync_UsesOnlyReadOnlyListCommand()
    {
        var resolver = new FakeResolver("C:\\tools\\qdl.exe");
        var runner = new FakeRunner(new ProcessExecutionResult(0, "EDL device detected", "", false));
        var service = new EdlProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.True(result.ToolAvailable);
        Assert.True(result.CommandSucceeded);
        Assert.Equal("QDL 已返回 EDL 设备信息", result.Status);
        Assert.Equal("qdl", resolver.LastToolId);
        Assert.Single(runner.Calls);
        Assert.Equal(new[] { "list" }, runner.Calls[0].Arguments);
    }

    [Fact]
    public async Task ProbeAsync_DoesNotRunWhenQdlIsMissing()
    {
        var resolver = new FakeResolver(null);
        var runner = new FakeRunner(new ProcessExecutionResult(0, "", "", false));
        var service = new EdlProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.False(result.ToolAvailable);
        Assert.False(result.CommandSucceeded);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public async Task ProbeAsync_ReportsDriverOrConnectionFailureWithoutWriteCommands()
    {
        var resolver = new FakeResolver("C:\\tools\\qdl.exe");
        var runner = new FakeRunner(new ProcessExecutionResult(1, "", "No EDL device found", false));
        var service = new EdlProbeService(resolver, runner);

        var result = await service.ProbeAsync();

        Assert.True(result.ToolAvailable);
        Assert.False(result.CommandSucceeded);
        Assert.Contains("No EDL device found", result.Detail);
        Assert.All(runner.Calls, call => Assert.Equal(new[] { "list" }, call.Arguments));
    }

    private sealed class FakeResolver(string? path) : IToolResolver
    {
        public string? LastToolId { get; private set; }

        public Task<string?> ResolveVerifiedAsync(
            string toolId,
            CancellationToken cancellationToken = default)
        {
            LastToolId = toolId;
            return Task.FromResult(path);
        }
    }

    private sealed class FakeRunner(ProcessExecutionResult result) : IProcessRunner
    {
        public List<(string Path, string[] Arguments)> Calls { get; } = [];

        public Task<ProcessExecutionResult> RunAsync(
            string executablePath,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((executablePath, arguments.ToArray()));
            return Task.FromResult(result);
        }
    }
}
