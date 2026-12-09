namespace MDMS.Domain.Entities;

public sealed class BulkCommandRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int RequestedById { get; set; }
    public string CommandType { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<MeterCommand> Commands { get; set; } = [];
}

public sealed class MeterCommand
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BulkCommandRequestId { get; set; }
    public BulkCommandRequest Request { get; set; } = null!;
    public int MeterId { get; set; }
    public Meter Meter { get; set; } = null!;
    public string Status { get; set; } = "Pending";
    public string? Result { get; set; }
}
