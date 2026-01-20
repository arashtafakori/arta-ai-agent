using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Chat;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatRepository : MongoRepositoryBase, IChatRepository
    {
        public MongoChatRepository(string connectionString) : base(connectionString)
        {
        }

        private IMongoCollection<BsonDocument> Collection => _database.GetCollection<BsonDocument>("Chats");

        public async Task<Chat?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await Collection.Find(filter).FirstOrDefaultAsync();
            return doc != null ? MapToDomain(doc) : null;
        }

        public async Task<Chat?> GetGeneralChatByUserIdAsync(string userId)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("UserId", userId),
                Builders<BsonDocument>.Filter.Eq("ChatMode", "general")
            );
            var doc = await Collection.Find(filter).FirstOrDefaultAsync();
            return doc != null ? MapToDomain(doc) : null;
        }

        public async Task<Chat?> GetSpecificChatByUserIdAndProviderIdAsync(string userId, string providerId)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("UserId", userId),
                Builders<BsonDocument>.Filter.Eq("ChatMode", "specific"),
                Builders<BsonDocument>.Filter.Eq("ProviderId", providerId)
            );
            var doc = await Collection.Find(filter).FirstOrDefaultAsync();
            return doc != null ? MapToDomain(doc) : null;
        }

        public async Task<IEnumerable<Chat>> GetByChatOptionIdAsync(string chatOptionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("ChatOptionId", chatOptionId);
            var docs = await Collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task<IEnumerable<Chat>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("ConversationProfileId", conversationProfileId);
            var docs = await Collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(Chat chat)
        {
            var doc = MapToBson(chat);
            await Collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Chat chat)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", chat.Id);
            var doc = MapToBson(chat);
            await Collection.ReplaceOneAsync(filter, doc);
        }

        private static Chat MapToDomain(BsonDocument doc)
        {
            return new Chat(
                id: doc["_id"].AsString,
                userId: doc["UserId"].AsString,
                chatOptionId: doc.Contains("ChatOptionId") && !doc["ChatOptionId"].IsBsonNull ? doc["ChatOptionId"].AsString : null,
                conversationProfileId: doc.Contains("ConversationProfileId") && !doc["ConversationProfileId"].IsBsonNull ? doc["ConversationProfileId"].AsString : null,
                chatMode: doc.Contains("ChatMode") && !doc["ChatMode"].IsBsonNull ? doc["ChatMode"].AsString : null,
                providerId: doc.Contains("ProviderId") && !doc["ProviderId"].IsBsonNull ? doc["ProviderId"].AsString : null,
                modelId: doc.Contains("ModelId") && !doc["ModelId"].IsBsonNull ? doc["ModelId"].AsString : null,
                cachedPreferences: doc.Contains("CachedPreferences") && !doc["CachedPreferences"].IsBsonNull ? doc["CachedPreferences"].AsString : null,
                versionId: doc["VersionId"].AsString,
                updatedAt: doc["UpdatedAt"].ToUniversalTime(),
                createdAt: doc["CreatedAt"].ToUniversalTime()
            );
        }

        private static BsonDocument MapToBson(Chat chat)
        {
            return new BsonDocument
            {
                { "_id", chat.Id },
                { "UserId", chat.UserId },
                { "ChatOptionId", (BsonValue)chat.ChatOptionId ?? BsonNull.Value },
                { "ConversationProfileId", (BsonValue)chat.ConversationProfileId ?? BsonNull.Value },
                { "ChatMode", (BsonValue)chat.ChatMode ?? BsonNull.Value },
                { "ProviderId", (BsonValue)chat.ProviderId ?? BsonNull.Value },
                { "ModelId", (BsonValue)chat.ModelId ?? BsonNull.Value },
                { "CachedPreferences", (BsonValue)chat.CachedPreferences ?? BsonNull.Value },
                { "VersionId", chat.VersionId },
                { "UpdatedAt", chat.UpdatedAt },
                { "CreatedAt", chat.CreatedAt }
            };
        }
    }
}

