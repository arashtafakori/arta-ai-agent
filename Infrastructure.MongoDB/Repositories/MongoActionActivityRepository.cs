using Application.Actions;
using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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
            var extracted = ExtractSetupFields(activity.Setup);
            var doc = new BsonDocument
            {
                { "_id", activity.Id },
                { "actionId", activity.ActionId },
                { "setup", activity.Setup != null ? (BsonValue)activity.Setup : BsonNull.Value },
                { "chatOptionId", extracted.ChatOptionId != null ? (BsonValue)extracted.ChatOptionId : BsonNull.Value },
                { "conversationProfileId", extracted.ConversationProfileId != null ? (BsonValue)extracted.ConversationProfileId : BsonNull.Value },
                { "providerId", extracted.ProviderId != null ? (BsonValue)extracted.ProviderId : BsonNull.Value },
                { "modelId", extracted.ModelId != null ? (BsonValue)extracted.ModelId : BsonNull.Value },
                { "targetCycleCount", activity.TargetCycleCount },
                { "isClosed", activity.IsClosed },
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
            var extracted = ExtractSetupFields(activity.Setup);
            var update = Builders<BsonDocument>.Update
                .Set("setup", activity.Setup != null ? (BsonValue)activity.Setup : BsonNull.Value)
                .Set("chatOptionId", extracted.ChatOptionId != null ? (BsonValue)extracted.ChatOptionId : BsonNull.Value)
                .Set("conversationProfileId", extracted.ConversationProfileId != null ? (BsonValue)extracted.ConversationProfileId : BsonNull.Value)
                .Set("providerId", extracted.ProviderId != null ? (BsonValue)extracted.ProviderId : BsonNull.Value)
                .Set("modelId", extracted.ModelId != null ? (BsonValue)extracted.ModelId : BsonNull.Value)
                .Set("targetCycleCount", activity.TargetCycleCount)
                .Set("isClosed", activity.IsClosed)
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
                targetCycleCount: doc.Contains("targetCycleCount") ? doc["targetCycleCount"].AsInt32 : 0,
                isClosed: doc.Contains("isClosed") ? doc["isClosed"].AsBoolean : false,
                setup: doc.Contains("setup") && !doc["setup"].IsBsonNull ? doc["setup"].AsString : null,
                cachedPreferences: doc.Contains("cachedPreferences") && !doc["cachedPreferences"].IsBsonNull ? doc["cachedPreferences"].AsString : null,
                status: doc["status"].AsString,
                createdAt: doc["createdAt"].ToUniversalTime(),
                updatedAt: doc["updatedAt"].ToUniversalTime()
            );
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ExtractSetupFields(string? setupJson)
        {
            if (string.IsNullOrWhiteSpace(setupJson))
            {
                return (null, null, null, null);
            }

            try
            {
                using var doc = JsonDocument.Parse(setupJson);
                var root = doc.RootElement;
                return (
                    root.TryGetProperty("ChatOptionId", out var chatOptionId) && chatOptionId.ValueKind == JsonValueKind.String ? chatOptionId.GetString() : null,
                    root.TryGetProperty("ConversationProfileId", out var conversationProfileId) && conversationProfileId.ValueKind == JsonValueKind.String ? conversationProfileId.GetString() : null,
                    root.TryGetProperty("ProviderId", out var providerId) && providerId.ValueKind == JsonValueKind.String ? providerId.GetString() : null,
                    root.TryGetProperty("ModelId", out var modelId) && modelId.ValueKind == JsonValueKind.String ? modelId.GetString() : null
                );
            }
            catch
            {
                return (null, null, null, null);
            }
        }
    }
}

