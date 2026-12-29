using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Aether.Tool.Services;

public enum DetectedUsbDeviceKind
{
    Other,
    Adb,
    Fastboot,
    Qualcomm9008
}

public sealed record WindowsUsbDevice(
    string Name,
    string InstanceId,
    IReadOnlyList<string> HardwareIds,
    DetectedUsbDeviceKind Kind,
    string DriverStatus,
    bool HasDriverProblem);

public sealed record WindowsDeviceDiscoverySnapshot(
    DateTimeOffset ScannedAt,
    int UsbDeviceCount,
    IReadOnlyList<WindowsUsbDevice> Devices)
{
    public int AdbCount => Devices.Count(device => device.Kind == DetectedUsbDeviceKind.Adb);
    public int FastbootCount => Devices.Count(device => device.Kind == DetectedUsbDeviceKind.Fastboot);
    public int Qualcomm9008Count => Devices.Count(device => device.Kind == DetectedUsbDeviceKind.Qualcomm9008);
    public int DriverProblemCount => Devices.Count(device => device.HasDriverProblem);

    public string Summary =>
        $"Windows USB：枚举 {UsbDeviceCount} 个节点；ADB {AdbCount}，Fastboot {FastbootCount}，Qualcomm 9008 {Qualcomm9008Count}，驱动异常 {DriverProblemCount}。";

    public string Details => Devices.Count == 0
        ? $"{Summary}{Environment.NewLine}未发现相关 Android / Qualcomm 接口或有问题的 USB 设备。"
        : Summary + Environment.NewLine + string.Join(
            Environment.NewLine + Environment.NewLine,
            Devices.Select(device =>
                $"{GetKindLabel(device.Kind)}：{device.Name}{Environment.NewLine}" +
                $"驱动：{device.DriverStatus}{Environment.NewLine}" +
                $"硬件 ID：{(device.HardwareIds.Count == 0 ? "不可用" : string.Join("; ", device.HardwareIds.Take(4)))}{Environment.NewLine}" +
                $"设备实例：{device.InstanceId}"));

    private static string GetKindLabel(DetectedUsbDeviceKind kind) => kind switch
    {
        DetectedUsbDeviceKind.Adb => "ADB 接口",
        DetectedUsbDeviceKind.Fastboot => "Fastboot 接口",
        DetectedUsbDeviceKind.Qualcomm9008 => "Qualcomm 9008 接口",
        _ => "USB 驱动诊断"
    };
}

public sealed class WindowsDeviceDiscoveryService
{
    private const uint DigcfPresent = 0x00000002;
    private const uint DigcfAllClasses = 0x00000004;
    private const uint SpdrpDeviceDescription = 0x00000000;
    private const uint SpdrpHardwareId = 0x00000001;
    private const uint SpdrpFriendlyName = 0x0000000C;
    private const uint DnStarted = 0x00000008;
    private const uint DnHasProblem = 0x00000400;
    private const int ErrorInsufficientBuffer = 122;
    private const int ErrorNoMoreItems = 259;
    private const int MaxEnumeratedUsbDevices = 512;
    private static readonly IntPtr InvalidHandle = new(-1);

    public Task<WindowsDeviceDiscoverySnapshot> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => Scan(cancellationToken), cancellationToken);

    public static DetectedUsbDeviceKind Classify(
        string? friendlyName,
        string? description,
        string? instanceId,
        IEnumerable<string>? hardwareIds)
    {
        var identifiers = hardwareIds is null ? string.Empty : string.Join(" ", hardwareIds);
        var searchable = $"{friendlyName} {description} {instanceId} {identifiers}".ToUpperInvariant();

        if (searchable.Contains("VID_05C6&PID_9008", StringComparison.Ordinal)
            || searchable.Contains("QDLOADER 9008", StringComparison.Ordinal)
            || searchable.Contains("QUALCOMM HS-USB QDLOADER", StringComparison.Ordinal))
            return DetectedUsbDeviceKind.Qualcomm9008;

        if (searchable.Contains("FASTBOOT", StringComparison.Ordinal)
            || searchable.Contains("BOOTLOADER INTERFACE", StringComparison.Ordinal))
            return DetectedUsbDeviceKind.Fastboot;

        if (searchable.Contains("ADB", StringComparison.Ordinal))
            return DetectedUsbDeviceKind.Adb;

        return DetectedUsbDeviceKind.Other;
    }

    private static WindowsDeviceDiscoverySnapshot Scan(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
            return new WindowsDeviceDiscoverySnapshot(DateTimeOffset.Now, 0, []);

        var deviceInfoSet = SetupDiGetClassDevsW(
            IntPtr.Zero, "USB", IntPtr.Zero, DigcfPresent | DigcfAllClasses);
        if (deviceInfoSet == InvalidHandle)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法枚举 Windows USB 设备。");

        var relevantDevices = new List<WindowsUsbDevice>();
        var deviceCount = 0;
        try
        {
            for (uint index = 0; index < MaxEnumeratedUsbDevices; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var deviceInfo = new SpDevInfoData { Size = (uint)Marshal.SizeOf<SpDevInfoData>() };
                if (!SetupDiEnumDeviceInfo(deviceInfoSet, index, ref deviceInfo))
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error == ErrorNoMoreItems)
                        break;

                    throw new Win32Exception(error, "读取 Windows USB 设备列表失败。");
                }

                deviceCount++;
                var instanceId = ReadInstanceId(deviceInfoSet, ref deviceInfo) ?? "未知设备实例";
                var friendlyName = ReadProperty(deviceInfoSet, ref deviceInfo, SpdrpFriendlyName);
                var description = ReadProperty(deviceInfoSet, ref deviceInfo, SpdrpDeviceDescription);
                var hardwareIds = ReadProperty(deviceInfoSet, ref deviceInfo, SpdrpHardwareId)
                    ?.Split('\0', StringSplitOptions.RemoveEmptyEntries)
                    ?? [];
                var kind = Classify(friendlyName, description, instanceId, hardwareIds);
                var driver = ReadDriverStatus(deviceInfo.DevInst);

                if (kind != DetectedUsbDeviceKind.Other || driver.HasProblem)
                {
                    relevantDevices.Add(new WindowsUsbDevice(
                        friendlyName ?? description ?? instanceId,
                        instanceId,
                        hardwareIds,
                        kind,
                        driver.Description,
                        driver.HasProblem));
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return new WindowsDeviceDiscoverySnapshot(DateTimeOffset.Now, deviceCount, relevantDevices);
    }

    private static string? ReadInstanceId(IntPtr deviceInfoSet, ref SpDevInfoData deviceInfo)
    {
        var builder = new StringBuilder(512);
        if (SetupDiGetDeviceInstanceIdW(deviceInfoSet, ref deviceInfo, builder, builder.Capacity, out var requiredSize))
            return builder.ToString();

        if (Marshal.GetLastWin32Error() != ErrorInsufficientBuffer || requiredSize <= builder.Capacity || requiredSize > 32768)
            return null;

        builder = new StringBuilder(requiredSize);
        return SetupDiGetDeviceInstanceIdW(deviceInfoSet, ref deviceInfo, builder, builder.Capacity, out _)
            ? builder.ToString()
            : null;
    }

    private static string? ReadProperty(IntPtr deviceInfoSet, ref SpDevInfoData deviceInfo, uint property)
    {
        var buffer = new byte[4096];
        if (!SetupDiGetDeviceRegistryPropertyW(
                deviceInfoSet, ref deviceInfo, property, out _, buffer, (uint)buffer.Length, out var requiredSize))
        {
            if (Marshal.GetLastWin32Error() != ErrorInsufficientBuffer || requiredSize <= buffer.Length || requiredSize > 65536)
                return null;

            buffer = new byte[requiredSize];
            if (!SetupDiGetDeviceRegistryPropertyW(
                    deviceInfoSet, ref deviceInfo, property, out _, buffer, (uint)buffer.Length, out requiredSize))
                return null;
        }

        var byteCount = (int)Math.Min(requiredSize, (uint)buffer.Length);
        return Encoding.Unicode.GetString(buffer, 0, byteCount).TrimEnd('\0');
    }

    private static (string Description, bool HasProblem) ReadDriverStatus(uint devInst)
    {
        var result = CmGetDevNodeStatus(out var status, out var problem, devInst, 0);
        if (result != 0)
            return ("Windows 未提供驱动状态", false);

        if ((status & DnHasProblem) != 0 || problem != 0)
            return ($"驱动或设备状态异常（问题代码 {problem}）", true);

        return (status & DnStarted) != 0
            ? ("驱动已启动", false)
            : ("设备已枚举；驱动尚未启动", false);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDevInfoData
    {
        public uint Size;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(
        IntPtr classGuid, string enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiEnumDeviceInfo", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInfo(
        IntPtr deviceInfoSet, uint memberIndex, ref SpDevInfoData deviceInfoData);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInstanceIdW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInstanceIdW(
        IntPtr deviceInfoSet, ref SpDevInfoData deviceInfoData, StringBuilder deviceInstanceId,
        int deviceInstanceIdSize, out int requiredSize);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceRegistryPropertyW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceRegistryPropertyW(
        IntPtr deviceInfoSet, ref SpDevInfoData deviceInfoData, uint property, out uint propertyRegDataType,
        [Out] byte[] propertyBuffer, uint propertyBufferSize, out uint requiredSize);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiDestroyDeviceInfoList", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_Status", SetLastError = false)]
    private static extern int CmGetDevNodeStatus(out uint status, out uint problem, uint devInst, uint flags);
}
