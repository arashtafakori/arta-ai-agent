using Infrastructure.PostgreSQL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.PostgreSQL;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ServiceDBContext>
{
    public ServiceDBContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=mydb;Username=myuser;Password=mypass";
        var options = new DbContextOptionsBuilder<ServiceDBContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new ServiceDBContext(options);
    }
}


