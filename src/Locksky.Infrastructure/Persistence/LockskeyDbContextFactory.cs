using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Locksky.Infrastructure.Persistence;

// solo se usa en tiempo de diseño para correr migraciones sin el API levantado
public class LockskeyDbContextFactory : IDesignTimeDbContextFactory<LockskeyDbContext>
{
    public LockskeyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LockskeyDbContext>()
            .UseNpgsql("Host=localhost;Database=locksky_dev;Username=postgres;Password=postgres")
            .Options;

        return new LockskeyDbContext(options);
    }
}
