using System.IO;
using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using Aether.Tool.Services;
using Aether.Tool.ViewModels;

namespace Aether.Tool;

public partial class MainWindow : Window
{
    private readonly ToolPackageManager _toolPackageManager;
    public MainWindow()
    {
        InitializeComponent();

        var userToolRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AETHER TOOL");

        var embeddedToolResolver = new EmbeddedToolResolver();
        var userToolResolver = new ToolResolver(userToolRoot);
        var bundledToolResolver = new ToolResolver();
        var toolResolver = new CompositeToolResolver(
            embeddedToolResolver,
            userToolResolver,
            bundledToolResolver);
        var processRunner = new ProcessRunner();
        var deviceProbeService = new DeviceProbeService(toolResolver, processRunner);
        var edlProbeService = new EdlProbeService(toolResolver, processRunner);
        var windowsDeviceDiscoveryService = new WindowsDeviceDiscoveryService();
        var deviceReportCatalog = new DeviceReportCatalog();
        _toolPackageManager = new ToolPackageManager(userToolRoot);

        DataContext = new MainWindowViewModel(
            deviceProbeService,
            _toolPackageManager,
            edlProbeService,
            windowsDeviceDiscoveryService,
            deviceReportCatalog);
    }

    private async void ImportToolsZip_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择本地 Platform-Tools ZIP 压缩包",
            Filter = "Platform-Tools archive (*.zip)|*.zip",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        if (DataContext is MainWindowViewModel viewModel)
            await viewModel.ImportToolsFromZipAsync(dialog.FileName);
    }

    private async void DownloadToolsFromMirror_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
            await viewModel.DownloadToolsFromMirrorAsync();
    }

    private void OpenSdkLicense_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(
                "https://developer.android.google.cn/tools/releases/platform-tools?hl=zh-cn")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开 Android SDK 许可页面：" + ex.Message, "AETHER TOOL",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ImportTools_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择官方 Platform-Tools 文件夹中的 adb.exe",
            Filter = "ADB executable (adb.exe)|adb.exe",
            FileName = "adb.exe",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        if (DataContext is MainWindowViewModel viewModel)
        {
            var sourceDirectory = Path.GetDirectoryName(dialog.FileName);
            if (!string.IsNullOrWhiteSpace(sourceDirectory))
                await viewModel.ImportToolsFromDirectoryAsync(sourceDirectory);
        }
    }

    private void ChooseBackupDirectory_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        var dialog = new OpenFolderDialog
        {
            Title = "选择本地备份与报告目录",
            FolderName = viewModel.BackupDirectoryPath,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) == true)
            viewModel.SetBackupDirectory(dialog.FolderName);
    }

    private void OpenBackupDirectory_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        try
        {
            Directory.CreateDirectory(viewModel.BackupDirectoryPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = viewModel.BackupDirectoryPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开目录：" + ex.Message, "AETHER TOOL",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
