using System.Globalization;

namespace MDMS.Domain.Entities;

public static class CommandSimulator
{
    public static (string Status, string Result) Execute(string commandType, bool active, decimal? latestReading)
        => commandType switch
        {
            "Ping" when active => ("Succeeded", "Meter reachable."),
            "Ping" => ("Failed", "Meter offline."),
            "RequestLatestReading" when latestReading.HasValue =>
                ("Succeeded", latestReading.Value.ToString(CultureInfo.InvariantCulture) + " kWh"),
            "RequestLatestReading" => ("Failed", "No stored reading."),
            _ => ("Failed", "Unsupported command.")
        };
}
