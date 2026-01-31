using Application.Actions;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoApiServiceRepository : MongoRepositoryBase, IApiServiceRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoApiServiceRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("api_services");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActionSetupId = Builders<BsonDocument>.IndexKeys.Ascending("actionSetupId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionSetupId));

            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("actionSetupId").Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));

            var uniqueBaseUrl = Builders<BsonDocument>.IndexKeys.Ascending("actionSetupId").Ascending("baseUrl");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueBaseUrl, uniqueOptions));
        }

        public async Task<ApiService?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ApiService>> GetByActionSetupIdAsync(string actionSetupId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionSetupId", actionSetupId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ApiService service)
        {
            var doc = new BsonDocument
            {
                { "_id", service.Id },
                { "actionSetupId", service.ActionSetupId },
                { "name", service.Name },
                { "description", service.Description != null ? (BsonValue)service.Description : BsonNull.Value },
                { "baseUrl", service.BaseUrl },
                { "createdAt", service.CreatedAt },
                { "updatedAt", service.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ApiService service)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", service.Id);
            var update = Builders<BsonDocument>.Update
                .Set("name", service.Name)
                .Set("description", service.Description != null ? (BsonValue)service.Description : BsonNull.Value)
                .Set("baseUrl", service.BaseUrl)
                .Set("updatedAt", service.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static ApiService MapToDomain(BsonDocument doc)
        {
            return new ApiService(
                id: doc["_id"].AsString,
                actionSetupId: doc["actionSetupId"].AsString,
                name: doc["name"].AsString,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                baseUrl: doc["baseUrl"].AsString,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : System.DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : System.DateTime.UtcNow
            );
        }
    }
}

