using Application.Actions;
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
            var indexKeysActionCategoryId = Builders<BsonDocument>.IndexKeys.Ascending("actionCategoryId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionCategoryId));
        }

        public async Task<ActionActivity?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ActionActivity>> GetByActionCategoryIdAsync(string actionCategoryId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionCategoryId", actionCategoryId);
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
                { "actionCategoryId", activity.ActionCategoryId },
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
                actionCategoryId: doc["actionCategoryId"].AsString,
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
                var legacy = ExtractLegacyFields(root);
                if (HasAnyValue(legacy))
                {
                    return legacy;
                }

                var mml = ExtractMmlFields(root);
                return (mml.ChatOptionId, mml.ConversationProfileId, mml.ProviderId, mml.ModelId);
            }
            catch
            {
                return (null, null, null, null);
            }
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ExtractLegacyFields(JsonElement root)
        {
            return (
                ReadString(root, "ChatOptionId"),
                ReadString(root, "ConversationProfileId"),
                ReadString(root, "ProviderId"),
                ReadString(root, "ModelId")
            );
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ExtractMmlFields(JsonElement root)
        {
            if (!TryGetProperty(root, "nodes", out var nodes) || nodes.ValueKind != JsonValueKind.Array)
            {
                if (!TryGetProperty(root, "objects", out nodes) || nodes.ValueKind != JsonValueKind.Array)
                {
                    return (null, null, null, null);
                }
            }

            string? chatOptionId = null;
            string? conversationProfileId = null;
            string? providerId = null;
            string? modelId = null;

            foreach (var item in nodes.EnumerateArray())
            {
                ExtractFromObject(item, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                if (HasAllRequired(chatOptionId, providerId, modelId))
                {
                    break;
                }
            }

            return (chatOptionId, conversationProfileId, providerId, modelId);
        }

        private static void ExtractFromObject(
            JsonElement element,
            ref string? chatOptionId,
            ref string? conversationProfileId,
            ref string? providerId,
            ref string? modelId)
        {
            if (TryGetProperty(element, "properties", out var properties) && properties.ValueKind == JsonValueKind.Object)
            {
                var functionality = ReadString(element, "functionality", "Functionality")?.Trim();
                if (string.Equals(functionality, "ai_agent", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryGetProperty(properties, "aiAgent", out var aiAgent) && aiAgent.ValueKind == JsonValueKind.Object)
                    {
                        if (TryGetProperty(aiAgent, "configuration", out var configuration) && configuration.ValueKind == JsonValueKind.Object)
                        {
                            if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                                providerAndModel.ValueKind == JsonValueKind.Object)
                            {
                                providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                                modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                            }
                            if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                                chatOption.ValueKind == JsonValueKind.Object)
                            {
                                chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                            }
                            if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                                conversationProfile.ValueKind == JsonValueKind.Object)
                            {
                                conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                            }
                        }
                    }
                }
                else if (TryGetProperty(properties, "mml", out var mml) && mml.ValueKind == JsonValueKind.Object)
                {
                    var enabledValue = ReadBool(mml, "enabled");
                    if (enabledValue == true)
                    {
                        if (TryGetProperty(mml, "configuration", out var configuration) && configuration.ValueKind == JsonValueKind.Object)
                        {
                            if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                                providerAndModel.ValueKind == JsonValueKind.Object)
                            {
                                providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                                modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                            }
                            if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                                chatOption.ValueKind == JsonValueKind.Object)
                            {
                                chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                            }
                            if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                                conversationProfile.ValueKind == JsonValueKind.Object)
                            {
                                conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                            }
                        }
                    }
                }
            }

            if (TryGetProperty(element, "nodes", out var nodes) && nodes.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in nodes.EnumerateArray())
                {
                    ExtractFromObject(child, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (HasAllRequired(chatOptionId, providerId, modelId))
                    {
                        break;
                    }
                }
            }
            else if (TryGetProperty(element, "children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray())
                {
                    ExtractFromObject(child, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (HasAllRequired(chatOptionId, providerId, modelId))
                    {
                        break;
                    }
                }
            }
        }

        private static bool HasAnyValue((string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) values)
        {
            return !string.IsNullOrEmpty(values.ChatOptionId) ||
                !string.IsNullOrEmpty(values.ConversationProfileId) ||
                !string.IsNullOrEmpty(values.ProviderId) ||
                !string.IsNullOrEmpty(values.ModelId);
        }

        private static bool HasAllRequired(string? chatOptionId, string? providerId, string? modelId)
        {
            return !string.IsNullOrEmpty(chatOptionId) &&
                !string.IsNullOrEmpty(providerId) &&
                !string.IsNullOrEmpty(modelId);
        }

        private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
            value = default;
            return false;
        }

        private static string? ReadString(JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
            return null;
        }

        private static bool? ReadBool(JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.True)
                {
                    return true;
                }
                if (TryGetProperty(element, name, out var falseValue) && falseValue.ValueKind == JsonValueKind.False)
                {
                    return false;
                }
            }
            return null;
        }
    }
}

