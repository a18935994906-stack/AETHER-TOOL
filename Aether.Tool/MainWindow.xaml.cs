using System.Windows;
using Aether.Tool.Services;
using Aether.Tool.ViewModels;

namespace Aether.Tool;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var toolResolver = new ToolResolver();
        var processRunner = new ProcessRunner();
        var deviceProbeService = new DeviceProbeService(toolResolver, processRunner);
        DataContext = new MainWindowViewModel(deviceProbeService);
    }
}
