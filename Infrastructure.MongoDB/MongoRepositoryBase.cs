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
        }

        protected virtual void EnsureIndexes() { }
    }
}


