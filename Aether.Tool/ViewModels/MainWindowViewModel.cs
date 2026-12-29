using System.Collections.ObjectModel;
using Aether.Tool.Infrastructure;
using Aether.Tool.Models;
using Aether.Tool.Services;

namespace Aether.Tool.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly DeviceProbeService _deviceProbeService;
    private readonly ToolPackageManager _toolPackageManager;
    private readonly PlatformToolsDownloader _platformToolsDownloader;
    private readonly EdlProbeService? _edlProbeService;
    private readonly WindowsDeviceDiscoveryService _windowsDeviceDiscoveryService;
    private readonly DeviceReportCatalog _deviceReportCatalog;
    private NavigationItem? _selectedNavigationItem;
    private string _deviceSummary = "尚未扫描设备";
    private string _adbStatus = "等待探测";
    private string _fastbootStatus = "等待探测";
    private string _edlStatus = "等待 Windows 设备识别";
    private string _probeDetails = "连接设备后，点击“扫描设备”。";
    private string _lastProbeTime = "从未扫描";
    private string _toolPackageStatus;
    private string _usbDeviceSummary = "尚未枚举 Windows USB 设备";
    private string _usbDeviceDetails = "扫描时会同时检查 Android 与 Qualcomm USB 接口和驱动状态。";
    private string _backupDirectoryPath;
    private string _reportStatus = "设备报告只保存汇总状态，不包含设备实例 ID 或个人文件。";
    private bool _isProbing;
    private bool _isImportingTools;
    private bool _hasAcceptedSdkLicense;
    private bool _hasProbeResult;

    public MainWindowViewModel(
        DeviceProbeService deviceProbeService,
        ToolPackageManager toolPackageManager,
        EdlProbeService? edlProbeService = null,
        WindowsDeviceDiscoveryService? windowsDeviceDiscoveryService = null,
        DeviceReportCatalog? deviceReportCatalog = null,
        PlatformToolsDownloader? platformToolsDownloader = null)
    {
        _deviceProbeService = deviceProbeService;
        _toolPackageManager = toolPackageManager;
        _platformToolsDownloader = platformToolsDownloader ?? new PlatformToolsDownloader();
        _edlProbeService = edlProbeService;
        _windowsDeviceDiscoveryService = windowsDeviceDiscoveryService ?? new WindowsDeviceDiscoveryService();
        _deviceReportCatalog = deviceReportCatalog ?? new DeviceReportCatalog();
        _toolPackageStatus = toolPackageManager.GetInstalledSummary();
        _backupDirectoryPath = _deviceReportCatalog.BackupDirectoryPath;
        Reports = new ObservableCollection<DeviceReportEntry>(_deviceReportCatalog.GetReports());

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("home", "⌂", "首页概览", "设备连接状态、协议工具状态与最近活动。"),
            new("device", "▣", "设备管理", "ADB 设备枚举与只读连接诊断。"),
            new("fastboot", "⌘", "Fastboot / FB", "Fastboot 环境识别与连接状态查看。"),
            new("edl", "▤", "Qualcomm EDL / 9008", "Windows USB / 驱动识别与 QDL 只读枚举。"),
            new("backup", "▧", "备份与历史", "本地报告目录、设备诊断报告与历史记录。"),
            new("settings", "⚙", "设置", "工具包状态、显示选项与应用信息。")
        };

        SelectedNavigationItem = NavigationItems[0];
        Logs = new ObservableCollection<LogEntry>
        {
            new(DateTime.Now.ToString("HH:mm:ss"), "INFO", "AETHER TOOL v0.3.0 已启动。"),
            new(DateTime.Now.ToString("HH:mm:ss"), "INFO", "当前版本仅执行只读设备枚举。")
        };

        RefreshDevicesCommand = new AsyncRelayCommand(
            RefreshDevicesAsync, () => !IsProbing && !IsImportingTools);
        SaveDeviceReportCommand = new AsyncRelayCommand(
            SaveDeviceReportAsync, () => _hasProbeResult && !IsProbing && !IsImportingTools);
        RefreshReportsCommand = new AsyncRelayCommand(
            RefreshReportsAsync, () => !IsProbing && !IsImportingTools);
        AddLog("INFO", _toolPackageStatus);
    }

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public ObservableCollection<LogEntry> Logs { get; }
    public ObservableCollection<DeviceReportEntry> Reports { get; }
    public AsyncRelayCommand RefreshDevicesCommand { get; }
    public AsyncRelayCommand SaveDeviceReportCommand { get; }
    public AsyncRelayCommand RefreshReportsCommand { get; }

    public NavigationItem? SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (SetProperty(ref _selectedNavigationItem, value))
            {
                OnPropertyChanged(nameof(CurrentPageTitle));
                OnPropertyChanged(nameof(CurrentPageDescription));
                OnPropertyChanged(nameof(CurrentPageStatus));
            }
        }
    }

    public string CurrentPageTitle => SelectedNavigationItem?.Title ?? "首页概览";
    public string CurrentPageDescription => SelectedNavigationItem?.Description ?? string.Empty;

    public string CurrentPageStatus => SelectedNavigationItem?.Id switch
    {
        "home" => "总览",
        "device" => "只读诊断",
        "fastboot" => "环境识别",
        "edl" => "设备与驱动只读诊断",
        "backup" => "本地报告历史",
        "settings" => "应用配置",
        _ => "工作区"
    };

    public string DeviceSummary
    {
        get => _deviceSummary;
        private set => SetProperty(ref _deviceSummary, value);
    }

    public string AdbStatus
    {
        get => _adbStatus;
        private set => SetProperty(ref _adbStatus, value);
    }

    public string FastbootStatus
    {
        get => _fastbootStatus;
        private set => SetProperty(ref _fastbootStatus, value);
    }

    public string EdlStatus
    {
        get => _edlStatus;
        private set => SetProperty(ref _edlStatus, value);
    }

    public string ProbeDetails
    {
        get => _probeDetails;
        private set => SetProperty(ref _probeDetails, value);
    }

    public string LastProbeTime
    {
        get => _lastProbeTime;
        private set => SetProperty(ref _lastProbeTime, value);
    }

    public string ToolPackageStatus
    {
        get => _toolPackageStatus;
        private set => SetProperty(ref _toolPackageStatus, value);
    }

    public string UsbDeviceSummary
    {
        get => _usbDeviceSummary;
        private set => SetProperty(ref _usbDeviceSummary, value);
    }

    public string UsbDeviceDetails
    {
        get => _usbDeviceDetails;
        private set => SetProperty(ref _usbDeviceDetails, value);
    }

    public string BackupDirectoryPath
    {
        get => _backupDirectoryPath;
        private set => SetProperty(ref _backupDirectoryPath, value);
    }

    public string ReportStatus
    {
        get => _reportStatus;
        private set => SetProperty(ref _reportStatus, value);
    }

    public bool IsImportingTools
    {
        get => _isImportingTools;
        private set
        {
            if (SetProperty(ref _isImportingTools, value))
            {
                RefreshDevicesCommand.NotifyCanExecuteChanged();
                SaveDeviceReportCommand.NotifyCanExecuteChanged();
                RefreshReportsCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(CanImportTools));
                OnPropertyChanged(nameof(CanDownloadTools));
            }
        }
    }

    public bool CanImportTools => !IsImportingTools && !IsProbing;
    public bool CanDownloadTools => HasAcceptedSdkLicense && CanImportTools;

    public bool HasAcceptedSdkLicense
    {
        get => _hasAcceptedSdkLicense;
        set
        {
            if (SetProperty(ref _hasAcceptedSdkLicense, value))
                OnPropertyChanged(nameof(CanDownloadTools));
        }
    }

    public bool IsProbing
    {
        get => _isProbing;
        private set
        {
            if (SetProperty(ref _isProbing, value))
            {
                RefreshDevicesCommand.NotifyCanExecuteChanged();
                SaveDeviceReportCommand.NotifyCanExecuteChanged();
                RefreshReportsCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(CanImportTools));
                OnPropertyChanged(nameof(CanDownloadTools));
            }
        }
    }

    public Task ImportToolsFromZipAsync(string archivePath) =>
        ImportToolsAsync("本地 ZIP", () => _toolPackageManager.ImportFromZipAsync(archivePath));

    public Task ImportToolsFromDirectoryAsync(string sourceDirectory) =>
        ImportToolsAsync("本地目录", () => _toolPackageManager.ImportFromDirectoryAsync(sourceDirectory));

    public Task DownloadToolsFromMirrorAsync() =>
        !HasAcceptedSdkLicense
            ? Task.CompletedTask
            : ImportToolsAsync(
                $"{PlatformToolsDownloader.MirrorName}（Platform-Tools {PlatformToolsDownloader.Version}）",
                () => _platformToolsDownloader.DownloadAndImportAsync(_toolPackageManager));

    public void SetBackupDirectory(string path)
    {
        try
        {
            _deviceReportCatalog.SetBackupDirectory(path);
            BackupDirectoryPath = _deviceReportCatalog.BackupDirectoryPath;
            ReportStatus = "本地备份目录已更新。";
            AddLog("INFO", "本地报告与备份目录已更新。");
            _ = RefreshReportsAsync();
        }
        catch (Exception ex)
        {
            ReportStatus = "目录设置失败：" + ex.Message;
            AddLog("ERROR", ReportStatus);
        }
    }

    private async Task SaveDeviceReportAsync()
    {
        if (!_hasProbeResult)
        {
            ReportStatus = "请先扫描设备，再保存本次诊断报告。";
            return;
        }

        try
        {
            var report = await Task.Run(() => _deviceReportCatalog.SaveReport(
                DeviceSummary,
                AdbStatus,
                FastbootStatus,
                EdlStatus,
                ToolPackageStatus));
            Reports.Insert(0, report);
            ReportStatus = $"已保存诊断报告：{report.FileName}";
            AddLog("INFO", "已将设备状态汇总保存到本地报告历史。");
        }
        catch (Exception ex)
        {
            ReportStatus = "报告保存失败：" + ex.Message;
            AddLog("ERROR", ReportStatus);
        }
    }

    private async Task RefreshReportsAsync()
    {
        try
        {
            var reports = await Task.Run(_deviceReportCatalog.GetReports);
            Reports.Clear();
            foreach (var report in reports)
                Reports.Add(report);
            ReportStatus = reports.Count == 0
                ? "目录中还没有设备报告。"
                : $"已载入 {reports.Count} 条本地设备报告。";
        }
        catch (Exception ex)
        {
            ReportStatus = "读取报告历史失败：" + ex.Message;
            AddLog("ERROR", ReportStatus);
        }
    }

    private async Task ImportToolsAsync(
        string sourceDescription,
        Func<Task<ToolPackageImportResult>> importOperation)
    {
        if (IsImportingTools || IsProbing)
            return;

        IsImportingTools = true;
        ToolPackageStatus = $"正在从{sourceDescription}导入工具并计算 SHA-256…";
        AddLog("RUN", $"开始从{sourceDescription}获取 Platform-Tools。");

        try
        {
            var result = await importOperation();
            ToolPackageStatus =
                $"已从{sourceDescription}导入 Platform-Tools {result.PackageVersion}（{result.ImportedFileCount} 个文件）；执行前会逐项校验 SHA-256。";
            AddLog("INFO",
                $"本地工具包导入完成：版本 {result.PackageVersion}，指纹 {result.PackageFingerprint[..12]}。");
        }
        catch (Exception ex)
        {
            ToolPackageStatus = "工具导入失败：" + ex.Message;
            AddLog("ERROR", ToolPackageStatus);
        }
        finally
        {
            IsImportingTools = false;
        }
    }

    private async Task RefreshDevicesAsync()
    {
        if (IsProbing || IsImportingTools)
            return;

        IsProbing = true;
        AddLog("RUN", "检查本地工具状态并尝试只读设备枚举。");
        ProbeDetails = "正在检查工具完整性；只有通过校验且成功启动的工具才会执行设备扫描…";

        try
        {
            WindowsDeviceDiscoverySnapshot? windowsDevices = null;
            try
            {
                windowsDevices = await _windowsDeviceDiscoveryService.ScanAsync();
                UsbDeviceSummary = windowsDevices.Summary;
                UsbDeviceDetails = windowsDevices.Details;
                AddLog("INFO", windowsDevices.Summary);
            }
            catch (Exception ex)
            {
                UsbDeviceSummary = "Windows USB 识别失败";
                UsbDeviceDetails = ex.Message;
                AddLog("WARN", "Windows USB / 驱动枚举失败：" + ex.Message);
            }

            var result = await _deviceProbeService.ProbeAsync();
            AdbStatus = result.AdbStatus;
            FastbootStatus = result.FastbootStatus;
            DeviceSummary = result.DeviceSummary;
            ProbeDetails = result.Detail + Environment.NewLine + Environment.NewLine
                + "Windows USB / 驱动诊断：" + Environment.NewLine
                + (windowsDevices?.Details ?? UsbDeviceDetails);
            if (_edlProbeService is not null)
            {
                var edlResult = await _edlProbeService.ProbeAsync();
                EdlStatus = edlResult.Status;
                ProbeDetails += Environment.NewLine + Environment.NewLine
                    + "Qualcomm EDL / 9008：" + edlResult.Detail;
                if (!edlResult.ToolAvailable && windowsDevices?.Qualcomm9008Count > 0)
                    EdlStatus = $"Windows 已发现 {windowsDevices.Qualcomm9008Count} 个 9008 接口；QDL 工具未就绪";
                else if (!edlResult.ToolAvailable)
                    EdlStatus = "未发现 9008 接口；QDL 工具未就绪";
                if (!edlResult.ToolAvailable)
                    AddLog("WARN", "QDL 尚未随本次构建内置；Windows USB 识别结果仍可用于 9008 连接诊断。");
                else if (!edlResult.CommandSucceeded)
                    AddLog("WARN", "QDL EDL 枚举未成功：" + edlResult.Status);
                else
                    AddLog("INFO", "QDL EDL 只读枚举完成。");
            }
            LastProbeTime = result.CheckedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            _hasProbeResult = true;
            SaveDeviceReportCommand.NotifyCanExecuteChanged();
            if (result.AdbDeviceCount is null && result.FastbootDeviceCount is null)
                AddLog("WARN", "设备扫描未获得有效结果：工具缺失、启动失败或执行异常；当前 0 不代表设备未连接。");
            else if (result.AdbDeviceCount is null || result.FastbootDeviceCount is null)
                AddLog("WARN", $"部分扫描完成：ADB {result.AdbDeviceCount?.ToString() ?? "未扫描"}，Fastboot {result.FastbootDeviceCount?.ToString() ?? "未扫描"}。");
            else
                AddLog("INFO", $"设备扫描完成：ADB {result.AdbDeviceCount}，Fastboot {result.FastbootDeviceCount}。");
        }
        catch (OperationCanceledException)
        {
            ProbeDetails = "设备探测已取消。";
            AddLog("WARN", "设备探测已取消。");
        }
        catch (Exception ex)
        {
            ProbeDetails = "设备探测失败：" + ex.Message;
            AddLog("ERROR", "设备探测失败：" + ex.Message);
        }
        finally
        {
            IsProbing = false;
        }
    }

    private void AddLog(string level, string message)
    {
        Logs.Insert(0, new LogEntry(DateTime.Now.ToString("HH:mm:ss"), level, message));
        while (Logs.Count > 100)
            Logs.RemoveAt(Logs.Count - 1);
    }
}
