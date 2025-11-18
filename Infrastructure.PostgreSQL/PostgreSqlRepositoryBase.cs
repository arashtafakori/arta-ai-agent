using System.Linq;
using Infrastructure.PostgreSQL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.PostgreSQL
{
    public abstract class PostgreSqlRepositoryBase
    {
        protected readonly ServiceDBContext _db;

        protected PostgreSqlRepositoryBase(string connectionString)
        {
            var options = new DbContextOptionsBuilder<ServiceDBContext>()
                .UseNpgsql(connectionString)
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
                .Options;

            _db = new ServiceDBContext(options);
            // Apply migrations to ensure schema is up to date
            // This will create the database and tables if they don't exist, or apply pending migrations
            _db.Database.Migrate();
        }
    }
}


