using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Roshan.Store.Api.Data;

public sealed class RoshanDesignTimeDbContextFactory : IDesignTimeDbContextFactory<RoshanDbContext>
{
    public RoshanDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ROSHAN_DB_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=RoshanStoreDb;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<RoshanDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new RoshanDbContext(options);
    }
}
