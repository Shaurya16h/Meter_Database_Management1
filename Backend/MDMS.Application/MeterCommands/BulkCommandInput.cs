using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.MeterCommands;

public sealed record BulkCommandInput(string CommandType, int[] MeterIds) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (CommandType is not ("Ping" or "RequestLatestReading"))
            yield return new("CommandType must be Ping or RequestLatestReading.", [nameof(CommandType)]);
        if (MeterIds is not { Length: > 0 and <= 500 } ||
            MeterIds.Any(id => id <= 0) || MeterIds.Distinct().Count() != MeterIds.Length)
            yield return new("Select 1 to 500 distinct positive meter IDs.", [nameof(MeterIds)]);
    }
}
