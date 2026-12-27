namespace Aether.Tool.Services;

public static class DeviceOutputParser
{
    public static int CountAuthorizedAdbDevices(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return 0;

        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => !line.StartsWith("List of devices attached", StringComparison.OrdinalIgnoreCase))
            .Count(line =>
            {
                var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                return fields.Length >= 2 &&
                       string.Equals(fields[1], "device", StringComparison.Ordinal);
            });
    }

    public static int CountFastbootDevices(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return 0;

        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Count(line =>
            {
                var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                return fields.Length == 2 &&
                       !string.IsNullOrWhiteSpace(fields[0]) &&
                       string.Equals(fields[1], "fastboot", StringComparison.OrdinalIgnoreCase);
            });
    }
}
