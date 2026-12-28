using Aether.Tool.Services;
using Xunit;

namespace Aether.Tool.Tests;

public sealed class DeviceReportCatalogTests
{
    [Fact]
    public void SaveReport_PersistsAggregateStatusAndReloadsHistory()
    {
        var root = Path.Combine(Path.GetTempPath(), "AetherReportCatalogTests", Guid.NewGuid().ToString("N"));
        var backupDirectory = Path.Combine(root, "selected-backups");

        try
        {
            var catalog = new DeviceReportCatalog(Path.Combine(root, "app-data"));
            catalog.SetBackupDirectory(backupDirectory);
            var saved = catalog.SaveReport(
                "ADB 0 / Fastboot 0",
                "工具未就绪",
                "工具未就绪",
                "未发现 9008 接口",
                "Platform-Tools 未导入");

            var reloaded = new DeviceReportCatalog(Path.Combine(root, "app-data"));
            var reports = reloaded.GetReports();

            Assert.Equal(Path.GetFullPath(backupDirectory), reloaded.BackupDirectoryPath);
            var report = Assert.Single(reports);
            Assert.Equal(saved.FileName, report.FileName);
            Assert.Equal("ADB 0 / Fastboot 0", report.DeviceSummary);
            Assert.Equal("工具未就绪", report.AdbStatus);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GetReports_IgnoresMalformedReportFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "AetherReportCatalogTests", Guid.NewGuid().ToString("N"));

        try
        {
            var catalog = new DeviceReportCatalog(root);
            Directory.CreateDirectory(Path.Combine(catalog.BackupDirectoryPath, "reports"));
            File.WriteAllText(
                Path.Combine(catalog.BackupDirectoryPath, "reports", "device-report-broken.json"),
                "{ not json");

            Assert.Empty(catalog.GetReports());
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
