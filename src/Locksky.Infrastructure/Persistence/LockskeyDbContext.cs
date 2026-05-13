using Locksky.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Locksky.Infrastructure.Persistence;

public class LockskeyDbContext : DbContext
{
    public LockskeyDbContext(DbContextOptions<LockskeyDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<ResetRequest> ResetRequests => Set<ResetRequest>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LockskeyDbContext).Assembly);
    }
}
