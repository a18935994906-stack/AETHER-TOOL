using System.IO;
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

        var userToolResolver = new ToolResolver(userToolRoot);
        var bundledToolResolver = new ToolResolver();
        var toolResolver = new CompositeToolResolver(userToolResolver, bundledToolResolver);
        var processRunner = new ProcessRunner();
        var deviceProbeService = new DeviceProbeService(toolResolver, processRunner);
        _toolPackageManager = new ToolPackageManager(userToolRoot);

        DataContext = new MainWindowViewModel(deviceProbeService, _toolPackageManager);
    }

    private async void InstallOfficialTools_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            this,
            "AETHER TOOL 将从 Google 官方服务器下载固定版本 Platform-Tools 37.0.3。继续即表示你已阅读并同意 Google Android SDK 许可条款。下载包会先校验官方仓库公布的 SHA-1，再计算本地文件 SHA-256。工具只安装到当前 Windows 用户目录，不会随 AETHER TOOL 公开发布包再分发。是否继续？",
            "Google Android SDK 许可与工具安装",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);

        if (answer != MessageBoxResult.Yes)
            return;

        try
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                var installer = new PlatformToolsInstaller(_toolPackageManager);
                var result = await installer.DownloadAndInstallAsync();
                viewModel.NotifyToolsInstalled(result);
                MessageBox.Show(this, "官方 Platform-Tools 已安装。现在可以扫描设备。", "安装完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "工具安装失败：" + ex.Message, "安装失败",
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
}
