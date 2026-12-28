using System.Collections.ObjectModel;
using Aether.Tool.Infrastructure;
using Aether.Tool.Models;
using Aether.Tool.Services;

namespace Aether.Tool.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly DeviceProbeService _deviceProbeService;
    private readonly ToolPackageManager _toolPackageManager;
    private readonly EdlProbeService? _edlProbeService;
    private NavigationItem? _selectedNavigationItem;
    private string _deviceSummary = "尚未扫描设备";
    private string _adbStatus = "等待探测";
    private string _fastbootStatus = "等待探测";
    private string _edlStatus = "未接入真实设备探测";
    private string _probeDetails = "连接设备后，点击“扫描设备”。";
    private string _lastProbeTime = "从未扫描";
    private string _toolPackageStatus;
    private bool _isProbing;
    private bool _isImportingTools;

    public MainWindowViewModel(
        DeviceProbeService deviceProbeService,
        ToolPackageManager toolPackageManager,
        EdlProbeService? edlProbeService = null)
    {
        _deviceProbeService = deviceProbeService;
        _toolPackageManager = toolPackageManager;
        _edlProbeService = edlProbeService;
        _toolPackageStatus = toolPackageManager.GetInstalledSummary();

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("home", "⌂", "首页概览", "设备连接状态、协议工具状态与最近活动。"),
            new("device", "▣", "设备管理", "ADB 设备枚举与只读连接诊断。"),
            new("fastboot", "⌘", "Fastboot / FB", "Fastboot 环境识别与连接状态查看。"),
            new("edl", "▤", "Qualcomm EDL / 9008", "通过内置 QDL 进行只读设备枚举；引导文件由用户自行准备。"),
            new("backup", "▧", "备份与历史", "备份索引、校验信息与操作记录。"),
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
        AddLog("INFO", _toolPackageStatus);
    }

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public ObservableCollection<LogEntry> Logs { get; }
    public AsyncRelayCommand RefreshDevicesCommand { get; }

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
        "edl" => "开发中",
        "backup" => "索引预览",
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

    public bool IsImportingTools
    {
        get => _isImportingTools;
        private set
        {
            if (SetProperty(ref _isImportingTools, value))
            {
                RefreshDevicesCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(CanImportTools));
            }
        }
    }

    public bool CanImportTools => !IsImportingTools && !IsProbing;

    public bool IsProbing
    {
        get => _isProbing;
        private set
        {
            if (SetProperty(ref _isProbing, value))
            {
                RefreshDevicesCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(CanImportTools));
            }
        }
    }

    public Task ImportToolsFromZipAsync(string archivePath) =>
        ImportToolsAsync("本地 ZIP", () => _toolPackageManager.ImportFromZipAsync(archivePath));

    public Task ImportToolsFromDirectoryAsync(string sourceDirectory) =>
        ImportToolsAsync("本地目录", () => _toolPackageManager.ImportFromDirectoryAsync(sourceDirectory));

    private async Task ImportToolsAsync(
        string sourceDescription,
        Func<Task<ToolPackageImportResult>> importOperation)
    {
        if (IsImportingTools || IsProbing)
            return;

        IsImportingTools = true;
        ToolPackageStatus = $"正在从{sourceDescription}导入工具并计算 SHA-256…";
        AddLog("RUN", $"开始从{sourceDescription}导入 Platform-Tools；仅访问本地文件，不会联网。");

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
            var result = await _deviceProbeService.ProbeAsync();
            AdbStatus = result.AdbStatus;
            FastbootStatus = result.FastbootStatus;
            DeviceSummary = result.DeviceSummary;
            ProbeDetails = result.Detail;
            if (_edlProbeService is not null)
            {
                var edlResult = await _edlProbeService.ProbeAsync();
                EdlStatus = edlResult.Status;
                ProbeDetails += Environment.NewLine + Environment.NewLine
                    + "Qualcomm EDL / 9008：" + edlResult.Detail;
                if (!edlResult.ToolAvailable)
                    AddLog("WARN", "QDL 尚未随本次构建内置，EDL 枚举未执行。");
                else if (!edlResult.CommandSucceeded)
                    AddLog("WARN", "QDL EDL 枚举未成功：" + edlResult.Status);
                else
                    AddLog("INFO", "QDL EDL 只读枚举完成。");
            }
            LastProbeTime = result.CheckedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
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
