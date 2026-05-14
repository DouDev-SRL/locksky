using System.Text.Json;
using Locksky.Core.Entities;
using Locksky.Infrastructure.Persistence;

namespace Locksky.API.Services;

public class AuditService
{
    private readonly LockskeyDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(LockskeyDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    // solo agrega al context — el caller hace el SaveChanges junto con el resto de la operación
    public void Register(string action, string entityType, string? entityId = null, Guid? userId = null, object? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            UserId = userId,
            Details = details is not null ? JsonSerializer.Serialize(details) : null,
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            Timestamp = DateTimeOffset.UtcNow
        });
    }
}
