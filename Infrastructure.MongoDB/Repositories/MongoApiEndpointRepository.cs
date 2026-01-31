using Application.Actions;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoApiEndpointRepository : MongoRepositoryBase, IApiEndpointRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoApiEndpointRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("api_endpoints");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysApiServiceId = Builders<BsonDocument>.IndexKeys.Ascending("apiServiceId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysApiServiceId));

            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("apiServiceId").Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));
        }

        public async Task<ApiEndpoint?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ApiEndpoint>> GetByApiServiceIdAsync(string apiServiceId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("apiServiceId", apiServiceId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ApiEndpoint endpoint)
        {
            var doc = new BsonDocument
            {
                { "_id", endpoint.Id },
                { "apiServiceId", endpoint.ApiServiceId },
                { "name", endpoint.Name },
                { "description", endpoint.Description != null ? (BsonValue)endpoint.Description : BsonNull.Value },
                { "type", endpoint.Type },
                { "definition", endpoint.Definition != null ? (BsonValue)endpoint.Definition : BsonNull.Value },
                { "createdAt", endpoint.CreatedAt },
                { "updatedAt", endpoint.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ApiEndpoint endpoint)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", endpoint.Id);
            var update = Builders<BsonDocument>.Update
                .Set("name", endpoint.Name)
                .Set("description", endpoint.Description != null ? (BsonValue)endpoint.Description : BsonNull.Value)
                .Set("type", endpoint.Type)
                .Set("definition", endpoint.Definition != null ? (BsonValue)endpoint.Definition : BsonNull.Value)
                .Set("updatedAt", endpoint.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static ApiEndpoint MapToDomain(BsonDocument doc)
        {
            return new ApiEndpoint(
                id: doc["_id"].AsString,
                apiServiceId: doc["apiServiceId"].AsString,
                name: doc["name"].AsString,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                type: doc.Contains("type") ? doc["type"].AsString : "REST",
                definition: doc.Contains("definition") && !doc["definition"].IsBsonNull ? doc["definition"].AsString : null,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : System.DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : System.DateTime.UtcNow
            );
        }
    }
}


