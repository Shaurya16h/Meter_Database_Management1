using System.ComponentModel.DataAnnotations;
using MDMS.Application.MeterCommands;
using MDMS.Domain.Entities;

var checks = new (string Name, bool Passed)[]
{
    ("valid ping", Valid("Ping", [1, 2])),
    ("maximum batch", Valid("RequestLatestReading", Enumerable.Range(1, 500).ToArray())),
    ("excess batch", !Valid("Ping", Enumerable.Range(1, 501).ToArray())),
    ("empty selection", !Valid("Ping", [])),
    ("missing selection", !Valid("Ping", null)),
    ("duplicate meters", !Valid("Ping", [1, 1])),
    ("invalid id", !Valid("Ping", [0])),
    ("unknown command", !Valid("Reset", [1])),
    ("reachable", CommandSimulator.Execute("Ping", true, null).Status == "Succeeded"),
    ("offline", CommandSimulator.Execute("Ping", false, null).Status == "Failed"),
    ("zero reading", CommandSimulator.Execute("RequestLatestReading", true, 0) == ("Succeeded", "0 kWh")),
    ("missing reading", CommandSimulator.Execute("RequestLatestReading", true, null).Status == "Failed")
};
foreach (var check in checks)
    Console.WriteLine($"{(check.Passed ? "PASS" : "FAIL")} {check.Name}");
return checks.All(c => c.Passed) ? 0 : 1;

static bool Valid(string type, int[] ids)
{
    var input = new BulkCommandInput(type, ids);
    return Validator.TryValidateObject(input, new ValidationContext(input), new List<ValidationResult>(), true);
}
