using System.Linq;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory
{
    public abstract class InMemoryRepositoryBase
    {
        protected readonly ServiceDBContext _db;

        // For the in-memory provider, we treat the provided string as the database name
        // so multiple repositories can share the same in-memory store when needed.
        protected InMemoryRepositoryBase(string databaseName)
        {
            var options = new DbContextOptionsBuilder<ServiceDBContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            _db = new ServiceDBContext(options);
        }
    }
}


