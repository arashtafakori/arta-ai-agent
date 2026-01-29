using Application.Actions;
using Artasoft.ActionFramework.Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionRepository : MongoRepositoryBase, IActionRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("actions");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));
        }

        public async Task<Artasoft.ActionFramework.Domain.Action?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<Artasoft.ActionFramework.Domain.Action>> GetAllAsync()
        {
            var docs = await _collection.Find(new BsonDocument()).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var doc = new BsonDocument
            {
                { "_id", action.Id },
                { "name", action.Name },
                { "description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value },
                { "createdAt", action.CreatedAt },
                { "updatedAt", action.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", action.Id);
            var update = Builders<BsonDocument>.Update
                .Set("name", action.Name)
                .Set("description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value)
                .Set("updatedAt", action.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static Artasoft.ActionFramework.Domain.Action MapToDomain(BsonDocument doc)
        {
            return new Artasoft.ActionFramework.Domain.Action(
                id: doc["_id"].AsString,
                name: doc["name"].AsString,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : DateTime.UtcNow
            );
        }
    }
}

