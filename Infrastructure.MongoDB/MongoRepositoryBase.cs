using MongoDB.Driver;

namespace Infrastructure.MongoDB
{
    public abstract class MongoRepositoryBase
    {
        protected readonly IMongoDatabase _database;

        protected MongoRepositoryBase(string connectionString)
        {
            var mongoUrl = new MongoUrl(connectionString);
            var clientSettings = MongoClientSettings.FromUrl(mongoUrl);
            var client = new MongoClient(clientSettings);
            _database = client.GetDatabase(mongoUrl.DatabaseName);

            // Ensure essential indexes are created by derived repositories
            EnsureIndexes();
        }

        protected virtual void EnsureIndexes() { }
    }
}


