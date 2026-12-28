using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class DeviceOutputParserTests
{
    [Fact]
    public void AdbParser_CountsOnlyAuthorizedDeviceRows()
    {
        const string output = """
            List of devices attached
            emulator-5554          device product:sdk_gphone model:Pixel
            R58M123456             unauthorized usb:1-2
            192.168.1.20:5555      device product:phone
            ABCDEF                 offline
            """;

        Assert.Equal(2, DeviceOutputParser.CountAuthorizedAdbDevices(output));
    }

    [Theory]
    [InlineData("")]
    [InlineData("List of devices attached")]
    [InlineData("ABCDEF unauthorized")]
    [InlineData("ABCDEF offline")]
    public void AdbParser_ReturnsZeroWhenNoAuthorizedDevices(string output)
    {
        Assert.Equal(0, DeviceOutputParser.CountAuthorizedAdbDevices(output));
    }

    [Theory]
    [InlineData("ABCDEF unauthorized", "unauthorized", 1)]
    [InlineData("ABCDEF offline", "offline", 1)]
    [InlineData("ABCDEF device", "device", 1)]
    [InlineData("ABCDEF unauthorized", "device", 0)]
    public void AdbParser_ClassifiesExactDeviceStates(string output, string state, int expected)
    {
        Assert.Equal(expected, DeviceOutputParser.CountAdbDevicesInState(output, state));
    }

    [Fact]
    public void FastbootParser_CountsOnlyTwoColumnFastbootRows()
    {
        const string output = """
            ABCDEF123456    fastboot
            XYZ987           fastboot
            warning: some diagnostic message
            """;

        Assert.Equal(2, DeviceOutputParser.CountFastbootDevices(output));
    }

    [Theory]
    [InlineData("")]
    [InlineData("waiting for any device")]
    [InlineData("warning: fastboot mode active")]
    [InlineData("ABCDEF offline")]
    public void FastbootParser_IgnoresNoiseAndOtherStates(string output)
    {
        Assert.Equal(0, DeviceOutputParser.CountFastbootDevices(output));
    }
}
