namespace Locksky.Core.Entities;

public class AuditLog
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public Guid? UserId { get; set; }

    // JSON con detalle adicional de la operación
    public string? Details { get; set; }

    public string? IpAddress { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}
