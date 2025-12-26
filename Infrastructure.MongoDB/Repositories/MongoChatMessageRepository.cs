using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatMessageRepository : MongoRepositoryBase, IChatMessageRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly ICurrentUserService _currentUserService;

        public MongoChatMessageRepository(string connectionString, ICurrentUserService currentUserService) : base(connectionString)
        {
            _currentUserService = currentUserService;
            _collection = _database.GetCollection<BsonDocument>("chat_messages");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var collection = _database.GetCollection<BsonDocument>("chat_messages");
            var indexKeysChatSessionId = Builders<BsonDocument>.IndexKeys.Ascending("chatSessionId");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysChatSessionId, new CreateIndexOptions { Unique = false }));

            var indexKeysSentAt = Builders<BsonDocument>.IndexKeys.Ascending("sentAt");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysSentAt, new CreateIndexOptions { Unique = false }));

            var indexKeysProfile = Builders<BsonDocument>.IndexKeys.Ascending("profile");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysProfile));
        }

        public IEnumerable<ChatMessage> GetByChatSessionId(string chatSessionId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSessionId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("sentAt"))
                .ToList()
                .Select(MapToDomain);
        }

        public ChatMessage? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(ChatMessage chatMessage)
        {
            var doc = new BsonDocument
            {
                { "_id", chatMessage.Id },
                { "profile", chatMessage.Profile },
                { "userId", chatMessage.UserId },
                { "chatSessionId", chatMessage.ChatSessionId },
                { "sender", chatMessage.Sender.ToString() },
                { "content", chatMessage.Content },
                { "sentAt", chatMessage.SentAt },
                { "isError", chatMessage.IsError },
                { "errorDetails", chatMessage.ErrorDetails != null ? (BsonValue)chatMessage.ErrorDetails : BsonNull.Value },
                { "logId", chatMessage.LogId != null ? (BsonValue)chatMessage.LogId : BsonNull.Value },
                { "versionId", chatMessage.VersionId },
                { "updatedAt", chatMessage.UpdatedAt }
            };
            _collection.InsertOne(doc);
        }

        public void Remove(ChatMessage chatMessage)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatMessage.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteOne(filter);

            // Also remove message logs
            var logsCollection = _database.GetCollection<BsonDocument>("chat_message_logs");
            var logsFilter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("messageId", chatMessage.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            logsCollection.DeleteMany(logsFilter);
        }

        public void UpdateInfo(ChatMessage chatMessage)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatMessage.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var update = Builders<BsonDocument>.Update
                .Set("content", chatMessage.Content)
                .Set("isError", chatMessage.IsError)
                .Set("errorDetails", chatMessage.ErrorDetails != null ? (BsonValue)chatMessage.ErrorDetails : BsonNull.Value)
                .Set("logId", chatMessage.LogId != null ? (BsonValue)chatMessage.LogId : BsonNull.Value)
                .Set("versionId", chatMessage.VersionId)
                .Set("updatedAt", chatMessage.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        public void Clear()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.Eq("profile", profile);
            _collection.DeleteMany(filter);

            var logsCollection = _database.GetCollection<BsonDocument>("chat_message_logs");
            logsCollection.DeleteMany(filter);
        }

        public void RemoveByChatSessionId(string chatSessionId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSessionId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteMany(filter);

            // Also remove message logs
            var logsCollection = _database.GetCollection<BsonDocument>("chat_message_logs");
            logsCollection.DeleteMany(filter);
        }

        private static ChatMessage MapToDomain(BsonDocument doc)
        {
            return new ChatMessage(
                id: doc["_id"].AsString,
                profile: doc.Contains("profile") && !doc["profile"].IsBsonNull ? doc["profile"].AsString : string.Empty,
                userId: doc["userId"].AsString,
                chatSessionId: doc["chatSessionId"].AsString,
                sender: Enum.Parse<MessageSender>(doc["sender"].AsString),
                content: doc["content"].AsString,
                sentAt: doc["sentAt"].ToUniversalTime(),
                isError: doc.Contains("isError") && !doc["isError"].IsBsonNull ? doc["isError"].AsBoolean : false,
                errorDetails: doc.Contains("errorDetails") && !doc["errorDetails"].IsBsonNull ? doc["errorDetails"].AsString : null,
                logId: doc.Contains("logId") && !doc["logId"].IsBsonNull ? doc["logId"].AsString : null,
                versionId: doc["versionId"].AsString,
                updatedAt: doc["updatedAt"].ToUniversalTime()
            );
        }
    }
}

