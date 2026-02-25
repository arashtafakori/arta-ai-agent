using Application.Actions;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionCategoryRepository : MongoRepositoryBase, IActionCategoryRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionCategoryRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_categories");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));
        }

        public async Task<Domain.ActionCategory?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<Domain.ActionCategory>> GetAllAsync()
        {
            var docs = await _collection.Find(new BsonDocument()).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(Domain.ActionCategory actionCategory)
        {
            var doc = new BsonDocument
            {
                { "_id", actionCategory.Id },
                { "name", actionCategory.Name ?? string.Empty },
                { "description", actionCategory.Description != null ? (BsonValue)actionCategory.Description : BsonNull.Value },
                { "builtIn", actionCategory.BuiltIn },
                { "createdAt", actionCategory.CreatedAt },
                { "updatedAt", actionCategory.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Domain.ActionCategory actionCategory)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", actionCategory.Id);
            var update = Builders<BsonDocument>.Update
                .Set("name", actionCategory.Name)
                .Set("description", actionCategory.Description != null ? (BsonValue)actionCategory.Description : BsonNull.Value)
                .Set("builtIn", actionCategory.BuiltIn)
                .Set("updatedAt", actionCategory.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static Domain.ActionCategory MapToDomain(BsonDocument doc)
        {
            return new Domain.ActionCategory(
                id: doc["_id"].AsString,
                name: doc.Contains("name") && !doc["name"].IsBsonNull ? doc["name"].AsString : string.Empty,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                builtIn: doc.Contains("builtIn") && doc["builtIn"].IsBoolean ? doc["builtIn"].AsBoolean : false,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : DateTime.UtcNow
            );
        }
    }
}

