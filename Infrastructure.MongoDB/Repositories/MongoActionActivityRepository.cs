using Application.Actions;
using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionActivityRepository : MongoRepositoryBase, IActionActivityRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionActivityRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_activities");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActionId = Builders<BsonDocument>.IndexKeys.Ascending("actionId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionId));
        }

        public async Task<ActionActivity?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ActionActivity>> GetByActionIdAsync(string actionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionId", actionId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task<IEnumerable<ActionActivity>> GetByChatOptionIdAsync(string chatOptionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("chatOptionId", chatOptionId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task<IEnumerable<ActionActivity>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("conversationProfileId", conversationProfileId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ActionActivity activity)
        {
            var doc = new BsonDocument
            {
                { "_id", activity.Id },
                { "actionId", activity.ActionId },
                { "chatOptionId", activity.ChatOptionId != null ? (BsonValue)activity.ChatOptionId : BsonNull.Value },
                { "conversationProfileId", activity.ConversationProfileId != null ? (BsonValue)activity.ConversationProfileId : BsonNull.Value },
                { "providerId", activity.ProviderId != null ? (BsonValue)activity.ProviderId : BsonNull.Value },
                { "modelId", activity.ModelId != null ? (BsonValue)activity.ModelId : BsonNull.Value },
                { "targetCycleCount", activity.TargetCycleCount },
                { "isClosed", activity.IsClosed },
                { "configuration", activity.Configuration != null ? (BsonValue)activity.Configuration : BsonNull.Value },
                { "cachedPreferences", activity.CachedPreferences != null ? (BsonValue)activity.CachedPreferences : BsonNull.Value },
                { "status", activity.Status },
                { "createdAt", activity.CreatedAt },
                { "updatedAt", activity.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ActionActivity activity)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", activity.Id);
            var update = Builders<BsonDocument>.Update
                .Set("chatOptionId", activity.ChatOptionId != null ? (BsonValue)activity.ChatOptionId : BsonNull.Value)
                .Set("conversationProfileId", activity.ConversationProfileId != null ? (BsonValue)activity.ConversationProfileId : BsonNull.Value)
                .Set("providerId", activity.ProviderId != null ? (BsonValue)activity.ProviderId : BsonNull.Value)
                .Set("modelId", activity.ModelId != null ? (BsonValue)activity.ModelId : BsonNull.Value)
                .Set("targetCycleCount", activity.TargetCycleCount)
                .Set("isClosed", activity.IsClosed)
                .Set("configuration", activity.Configuration != null ? (BsonValue)activity.Configuration : BsonNull.Value)
                .Set("cachedPreferences", activity.CachedPreferences != null ? (BsonValue)activity.CachedPreferences : BsonNull.Value)
                .Set("status", activity.Status)
                .Set("updatedAt", activity.UpdatedAt);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static ActionActivity MapToDomain(BsonDocument doc)
        {
            return new ActionActivity(
                id: doc["_id"].AsString,
                actionId: doc["actionId"].AsString,
                chatOptionId: doc.Contains("chatOptionId") && !doc["chatOptionId"].IsBsonNull ? doc["chatOptionId"].AsString : null,
                conversationProfileId: doc.Contains("conversationProfileId") && !doc["conversationProfileId"].IsBsonNull ? doc["conversationProfileId"].AsString : null,
                providerId: doc.Contains("providerId") && !doc["providerId"].IsBsonNull ? doc["providerId"].AsString : null,
                modelId: doc.Contains("modelId") && !doc["modelId"].IsBsonNull ? doc["modelId"].AsString : null,
                targetCycleCount: doc.Contains("targetCycleCount") ? doc["targetCycleCount"].AsInt32 : 0,
                isClosed: doc.Contains("isClosed") ? doc["isClosed"].AsBoolean : false,
                configuration: doc.Contains("configuration") && !doc["configuration"].IsBsonNull ? doc["configuration"].AsString : null,
                cachedPreferences: doc.Contains("cachedPreferences") && !doc["cachedPreferences"].IsBsonNull ? doc["cachedPreferences"].AsString : null,
                status: doc["status"].AsString,
                createdAt: doc["createdAt"].ToUniversalTime(),
                updatedAt: doc["updatedAt"].ToUniversalTime()
            );
        }
    }
}

