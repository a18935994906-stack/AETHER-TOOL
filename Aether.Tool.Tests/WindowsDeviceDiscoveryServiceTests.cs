using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class WindowsDeviceDiscoveryServiceTests
{
    [Fact]
    public void Classify_RecognizesQualcomm9008HardwareId()
    {
        var result = WindowsDeviceDiscoveryService.Classify(
            "Unknown USB Device",
            "USB Composite Device",
            @"USB\VID_05C6&PID_9008\123456",
            [@"USB\VID_05C6&PID_9008"]);

        Assert.Equal(DetectedUsbDeviceKind.Qualcomm9008, result);
    }

    [Fact]
    public void Classify_RecognizesFastbootInterface()
    {
        var result = WindowsDeviceDiscoveryService.Classify(
            "Android Bootloader Interface",
            "USB Device",
            @"USB\VID_18D1&PID_D00D\ABC",
            []);

        Assert.Equal(DetectedUsbDeviceKind.Fastboot, result);
    }

    [Fact]
    public void Classify_RecognizesAdbInterface()
    {
        var result = WindowsDeviceDiscoveryService.Classify(
            "Android Composite ADB Interface",
            "USB Device",
            @"USB\VID_18D1&PID_4EE7\ABC",
            []);

        Assert.Equal(DetectedUsbDeviceKind.Adb, result);
    }

    [Fact]
    public void Classify_LeavesUnrecognizedUsbDeviceAsOther()
    {
        var result = WindowsDeviceDiscoveryService.Classify(
            "USB Composite Device",
            "USB Device",
            @"USB\VID_1234&PID_5678\ABC",
            []);

        Assert.Equal(DetectedUsbDeviceKind.Other, result);
    }
}
