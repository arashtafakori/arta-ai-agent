using Application.Actions;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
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
            var indexKeysActionCategoryId = Builders<BsonDocument>.IndexKeys.Ascending("actionCategoryId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionCategoryId));

            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("actionCategoryId").Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));
        }

        public async Task<Domain.Action?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<Domain.Action>> GetByActionCategoryIdAsync(string actionCategoryId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionCategoryId", actionCategoryId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(Domain.Action action)
        {
            var doc = new BsonDocument
            {
                { "_id", action.Id },
                { "actionCategoryId", action.ActionCategoryId },
                { "builtIn", action.BuiltIn },
                { "name", action.Name },
                { "objects", action.Objects != null ? (BsonValue)action.Objects : BsonNull.Value },
                { "layouts", action.Layouts != null ? (BsonValue)action.Layouts : BsonNull.Value },
                { "createdAt", action.CreatedAt },
                { "updatedAt", action.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Domain.Action action)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", action.Id);
            var update = Builders<BsonDocument>.Update
                .Set("builtIn", action.BuiltIn)
                .Set("name", action.Name)
                .Set("objects", action.Objects != null ? (BsonValue)action.Objects : BsonNull.Value)
                .Set("layouts", action.Layouts != null ? (BsonValue)action.Layouts : BsonNull.Value)
                .Set("updatedAt", action.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static Domain.Action MapToDomain(BsonDocument doc)
        {
            return new Domain.Action(
                id: doc["_id"].AsString,
                actionCategoryId: doc["actionCategoryId"].AsString,
                builtInValue: doc.Contains("builtIn") && doc["builtIn"].IsBoolean ? doc["builtIn"].AsBoolean : false,
                name: doc["name"].AsString,
                objects: doc.Contains("objects") && !doc["objects"].IsBsonNull ? doc["objects"].AsString : null,
                layouts: doc.Contains("layouts") && !doc["layouts"].IsBsonNull ? doc["layouts"].AsString : null,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : System.DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : System.DateTime.UtcNow
            );
        }
    }
}
