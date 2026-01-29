using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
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
            var indexKeysActionId = Builders<BsonDocument>.IndexKeys.Ascending("actionId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionId));

            var uniqueKeys = Builders<BsonDocument>.IndexKeys.Ascending("actionId").Ascending("name");
            var uniqueOptions = new CreateIndexOptions { Unique = true };
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(uniqueKeys, uniqueOptions));
        }

        public async Task<ActionSetup?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ActionSetup>> GetByActionIdAsync(string actionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionId", actionId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ActionSetup setup)
        {
            var doc = new BsonDocument
            {
                { "_id", setup.Id },
                { "actionId", setup.ActionId },
                { "protected", setup.Protected },
                { "name", setup.Name },
                { "chatOptionId", setup.ChatOptionId != null ? (BsonValue)setup.ChatOptionId : BsonNull.Value },
                { "conversationProfileId", setup.ConversationProfileId != null ? (BsonValue)setup.ConversationProfileId : BsonNull.Value },
                { "providerId", setup.ProviderId != null ? (BsonValue)setup.ProviderId : BsonNull.Value },
                { "modelId", setup.ModelId != null ? (BsonValue)setup.ModelId : BsonNull.Value },
                { "chatOptionSetup", setup.ChatOptionSetup != null ? (BsonValue)setup.ChatOptionSetup : BsonNull.Value },
                { "conversationProfileSetup", setup.ConversationProfileSetup != null ? (BsonValue)setup.ConversationProfileSetup : BsonNull.Value },
                { "steps", setup.Steps != null ? (BsonValue)setup.Steps : BsonNull.Value },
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
                .Set("protected", setup.Protected)
                .Set("name", setup.Name)
                .Set("chatOptionId", setup.ChatOptionId != null ? (BsonValue)setup.ChatOptionId : BsonNull.Value)
                .Set("conversationProfileId", setup.ConversationProfileId != null ? (BsonValue)setup.ConversationProfileId : BsonNull.Value)
                .Set("providerId", setup.ProviderId != null ? (BsonValue)setup.ProviderId : BsonNull.Value)
                .Set("modelId", setup.ModelId != null ? (BsonValue)setup.ModelId : BsonNull.Value)
                .Set("chatOptionSetup", setup.ChatOptionSetup != null ? (BsonValue)setup.ChatOptionSetup : BsonNull.Value)
                .Set("conversationProfileSetup", setup.ConversationProfileSetup != null ? (BsonValue)setup.ConversationProfileSetup : BsonNull.Value)
                .Set("steps", setup.Steps != null ? (BsonValue)setup.Steps : BsonNull.Value)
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
                actionId: doc["actionId"].AsString,
                protectedValue: doc.Contains("protected") && doc["protected"].IsBoolean ? doc["protected"].AsBoolean : false,
                name: doc["name"].AsString,
                chatOptionId: doc.Contains("chatOptionId") && !doc["chatOptionId"].IsBsonNull ? doc["chatOptionId"].AsString : null,
                conversationProfileId: doc.Contains("conversationProfileId") && !doc["conversationProfileId"].IsBsonNull ? doc["conversationProfileId"].AsString : null,
                providerId: doc.Contains("providerId") && !doc["providerId"].IsBsonNull ? doc["providerId"].AsString : null,
                modelId: doc.Contains("modelId") && !doc["modelId"].IsBsonNull ? doc["modelId"].AsString : null,
                chatOptionSetup: doc.Contains("chatOptionSetup") && !doc["chatOptionSetup"].IsBsonNull ? doc["chatOptionSetup"].AsString : null,
                conversationProfileSetup: doc.Contains("conversationProfileSetup") && !doc["conversationProfileSetup"].IsBsonNull ? doc["conversationProfileSetup"].AsString : null,
                steps: doc.Contains("steps") && !doc["steps"].IsBsonNull ? doc["steps"].AsString : null,
                layouts: doc.Contains("layouts") && !doc["layouts"].IsBsonNull ? doc["layouts"].AsString : null,
                createdAt: doc.Contains("createdAt") ? doc["createdAt"].ToUniversalTime() : System.DateTime.UtcNow,
                updatedAt: doc.Contains("updatedAt") ? doc["updatedAt"].ToUniversalTime() : System.DateTime.UtcNow
            );
        }
    }
}
