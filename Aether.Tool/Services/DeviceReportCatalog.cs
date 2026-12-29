using System.IO;
using System.Text.Json;

namespace Aether.Tool.Services;

public sealed record DeviceReportEntry(
    DateTimeOffset CreatedAt,
    string FileName,
    string DeviceSummary,
    string AdbStatus,
    string FastbootStatus,
    string EdlStatus,
    string ToolStatus);

public sealed class DeviceReportCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _applicationDataDirectory;
    private readonly string _settingsPath;
    private string _backupDirectoryPath;

    public DeviceReportCatalog(string? applicationDataDirectory = null)
    {
        _applicationDataDirectory = Path.GetFullPath(applicationDataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AETHER TOOL"));
        _settingsPath = Path.Combine(_applicationDataDirectory, "backup-location.json");
        _backupDirectoryPath = LoadBackupDirectory()
            ?? Path.Combine(_applicationDataDirectory, "Backups");
    }

    public string BackupDirectoryPath => _backupDirectoryPath;

    public void SetBackupDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("请选择有效的本地备份目录。", nameof(path));

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(fullPath);
        Directory.CreateDirectory(_applicationDataDirectory);

        var temporaryPath = _settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(
                temporaryPath,
                JsonSerializer.Serialize(new BackupLocation(fullPath), JsonOptions),
                new System.Text.UTF8Encoding(false));
            File.Move(temporaryPath, _settingsPath, overwrite: true);
            _backupDirectoryPath = fullPath;
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public DeviceReportEntry SaveReport(
        string deviceSummary,
        string adbStatus,
        string fastbootStatus,
        string edlStatus,
        string toolStatus)
    {
        Directory.CreateDirectory(_backupDirectoryPath);
        var reportsDirectory = Path.Combine(_backupDirectoryPath, "reports");
        Directory.CreateDirectory(reportsDirectory);

        var createdAt = DateTimeOffset.Now;
        var fileName = $"device-report-{createdAt:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json";
        var entry = new DeviceReportEntry(
            createdAt,
            fileName,
            deviceSummary,
            adbStatus,
            fastbootStatus,
            edlStatus,
            toolStatus);
        var document = new DeviceReportDocument(
            SchemaVersion: 1,
            entry.CreatedAt,
            entry.DeviceSummary,
            entry.AdbStatus,
            entry.FastbootStatus,
            entry.EdlStatus,
            entry.ToolStatus);

        File.WriteAllText(
            Path.Combine(reportsDirectory, fileName),
            JsonSerializer.Serialize(document, JsonOptions),
            new System.Text.UTF8Encoding(false));
        return entry;
    }

    public IReadOnlyList<DeviceReportEntry> GetReports()
    {
        var reportsDirectory = Path.Combine(_backupDirectoryPath, "reports");
        if (!Directory.Exists(reportsDirectory))
            return [];

        var reports = new List<DeviceReportEntry>();
        foreach (var path in Directory.EnumerateFiles(reportsDirectory, "device-report-*.json"))
        {
            try
            {
                var document = JsonSerializer.Deserialize<DeviceReportDocument>(
                    File.ReadAllText(path), JsonOptions);
                if (document is null || document.SchemaVersion != 1)
                    continue;

                reports.Add(new DeviceReportEntry(
                    document.CreatedAt,
                    Path.GetFileName(path),
                    document.DeviceSummary,
                    document.AdbStatus,
                    document.FastbootStatus,
                    document.EdlStatus,
                    document.ToolStatus));
            }
            catch (JsonException)
            {
                // Ignore damaged or manually edited report files and keep listing valid records.
            }
            catch (IOException)
            {
                // A report may be temporarily unavailable while another process is writing it.
            }
        }

        return reports.OrderByDescending(report => report.CreatedAt).ToArray();
    }

    private string? LoadBackupDirectory()
    {
        if (!File.Exists(_settingsPath))
            return null;

        try
        {
            var location = JsonSerializer.Deserialize<BackupLocation>(File.ReadAllText(_settingsPath));
            if (location is null || string.IsNullOrWhiteSpace(location.Path) || !Path.IsPathRooted(location.Path))
                return null;

            return Path.GetFullPath(location.Path);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private sealed record BackupLocation(string Path);

    private sealed record DeviceReportDocument(
        int SchemaVersion,
        DateTimeOffset CreatedAt,
        string DeviceSummary,
        string AdbStatus,
        string FastbootStatus,
        string EdlStatus,
        string ToolStatus);
}
