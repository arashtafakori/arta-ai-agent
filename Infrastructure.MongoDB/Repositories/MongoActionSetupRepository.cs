using Application.Actions;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionSetupRepository : MongoRepositoryBase, IActionSetupRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionSetupRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_setups");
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

        public async Task<ActionSetup?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ActionSetup>> GetByActionCategoryIdAsync(string actionCategoryId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionCategoryId", actionCategoryId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ActionSetup setup)
        {
            var doc = new BsonDocument
            {
                { "_id", setup.Id },
                { "actionCategoryId", setup.ActionCategoryId },
                { "builtIn", setup.BuiltIn },
                { "name", setup.Name },
                { "objects", setup.Objects != null ? (BsonValue)setup.Objects : BsonNull.Value },
                { "layouts", setup.Layouts != null ? (BsonValue)setup.Layouts : BsonNull.Value },
                { "createdAt", setup.CreatedAt },
                { "updatedAt", setup.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ActionSetup setup)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", setup.Id);
            var update = Builders<BsonDocument>.Update
                .Set("builtIn", setup.BuiltIn)
                .Set("name", setup.Name)
                .Set("objects", setup.Objects != null ? (BsonValue)setup.Objects : BsonNull.Value)
                .Set("layouts", setup.Layouts != null ? (BsonValue)setup.Layouts : BsonNull.Value)
                .Set("updatedAt", setup.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static ActionSetup MapToDomain(BsonDocument doc)
        {
            return new ActionSetup(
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
