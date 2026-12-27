namespace Aether.Tool.Models;

public sealed record DeviceProbeSnapshot(
    DateTimeOffset CheckedAt,
    string AdbStatus,
    string FastbootStatus,
    string DeviceSummary,
    int? AdbDeviceCount,
    int? FastbootDeviceCount,
    string Detail);
