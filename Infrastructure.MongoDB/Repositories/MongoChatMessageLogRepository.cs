using Application;
using Application.ChatMessageLogs;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatMessageLogRepository : MongoRepositoryBase, IChatMessageLogRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly ICurrentUserService _currentUserService;

        public MongoChatMessageLogRepository(string connectionString, ICurrentUserService currentUserService) : base(connectionString)
        {
            _currentUserService = currentUserService;
            _collection = _database.GetCollection<BsonDocument>("chat_message_logs");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var collection = _database.GetCollection<BsonDocument>("chat_message_logs");
            
            var indexKeysChatSessionId = Builders<BsonDocument>.IndexKeys.Ascending("chatSessionId");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysChatSessionId, new CreateIndexOptions { Unique = false }));

            var indexKeysCreatedAt = Builders<BsonDocument>.IndexKeys.Ascending("createdAt");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysCreatedAt, new CreateIndexOptions { Unique = false }));

            var indexKeysMessageId = Builders<BsonDocument>.IndexKeys.Ascending("messageId");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysMessageId, new CreateIndexOptions { Unique = false }));

            var indexKeysProfile = Builders<BsonDocument>.IndexKeys.Ascending("profile");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysProfile));
        }

        public void Add(ChatMessageLog log)
        {
            var doc = MapToBson(log);
            _collection.InsertOne(doc);
        }

        public void Update(ChatMessageLog log)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", log.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = MapToBson(log);
            _collection.ReplaceOne(filter, doc);
        }

        public ChatMessageLog? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public IEnumerable<ChatMessageLog> GetByChatSessionId(string chatSessionId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSessionId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("createdAt"))
                .ToList()
                .Select(MapToDomain);
        }

        public IEnumerable<ChatMessageLog> GetByMessageId(string messageId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("messageId", messageId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("createdAt"))
                .ToList()
                .Select(MapToDomain);
        }

        public void RemoveByChatSessionId(string chatSessionId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSessionId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteMany(filter);
        }

        public void RemoveByMessageId(string messageId)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("messageId", messageId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteMany(filter);
        }

        private static ChatMessageLog MapToDomain(BsonDocument doc)
        {
            return new ChatMessageLog
            {
                Id = doc["_id"].AsString,
                Profile = GetString(doc, "profile") ?? GetString(doc, "Profile") ?? "",
                ChatSessionId = GetString(doc, "chatSessionId") ?? GetString(doc, "ChatSessionId") ?? "",
                MessageId = GetString(doc, "messageId") ?? GetString(doc, "MessageId"),
                UserId = GetString(doc, "userId") ?? GetString(doc, "UserId"),
                ProviderId = GetString(doc, "providerId") ?? GetString(doc, "ProviderId") ?? "",
                ProviderName = GetString(doc, "providerName") ?? GetString(doc, "ProviderName") ?? "",
                ModelId = GetString(doc, "modelId") ?? GetString(doc, "ModelId") ?? "",
                ModelName = GetString(doc, "modelName") ?? GetString(doc, "ModelName") ?? "",
                ModelVersion = GetString(doc, "modelVersion") ?? GetString(doc, "ModelVersion") ?? "",
                SystemMessage = GetString(doc, "systemMessage") ?? GetString(doc, "SystemMessage"),
                ChatOptionMarkdown = GetString(doc, "chatOptionMarkdown") ?? GetString(doc, "ChatOptionMarkdown"),
                ConversationProfileMarkdown = GetString(doc, "conversationProfileMarkdown") ?? GetString(doc, "ConversationProfileMarkdown"),
                UserMessage = GetString(doc, "userMessage") ?? GetString(doc, "UserMessage"),
                MessageType = Enum.Parse<LogMessageType>(GetString(doc, "messageType") ?? GetString(doc, "MessageType") ?? "Request"),
                ParentLogId = GetString(doc, "parentLogId") ?? GetString(doc, "ParentLogId"),
                ChatMessageLogRefId = GetString(doc, "chatMessageLogRefId") ?? GetString(doc, "ChatMessageLogRefId"),
                IsSuccessful = GetBool(doc, "isSuccessful") ?? GetBool(doc, "IsSuccessful") ?? false,
                ResultContent = GetString(doc, "resultContent") ?? GetString(doc, "ResultContent"),
                ErrorMessage = GetString(doc, "errorMessage") ?? GetString(doc, "ErrorMessage"),
                InputTokens = GetInt(doc, "inputTokens") ?? GetInt(doc, "InputTokens"),
                OutputTokens = GetInt(doc, "outputTokens") ?? GetInt(doc, "OutputTokens"),
                TotalTokens = GetInt(doc, "totalTokens") ?? GetInt(doc, "TotalTokens"),
                ExecutionDurationMs = GetLong(doc, "executionDurationMs") ?? GetLong(doc, "ExecutionDurationMs") ?? 0,
                CreatedAt = doc["createdAt"].ToUniversalTime(),
                RawBodyResponse = GetString(doc, "rawBodyResponse") ?? GetString(doc, "RawBodyResponse") ?? GetString(doc, "rawJsonResponse") ?? GetString(doc, "RawJsonResponse"),
                RawBodyRequest = GetString(doc, "rawBodyRequest") ?? GetString(doc, "RawBodyRequest") ?? GetString(doc, "rawJsonRequest") ?? GetString(doc, "RawJsonRequest")
            };
        }

        private static string? GetString(BsonDocument doc, string key)
        {
            return doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].AsString : null;
        }

        private static int? GetInt(BsonDocument doc, string key)
        {
            return doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].ToInt32() : null;
        }

        private static long? GetLong(BsonDocument doc, string key)
        {
            return doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].ToInt64() : null;
        }

        private static bool? GetBool(BsonDocument doc, string key)
        {
            return doc.Contains(key) && !doc[key].IsBsonNull ? doc[key].AsBoolean : null;
        }

        private static BsonDocument MapToBson(ChatMessageLog log)
        {
            return new BsonDocument
            {
                { "_id", log.Id },
                { "profile", log.Profile },
                { "chatSessionId", log.ChatSessionId },
                { "messageId", log.MessageId != null ? (BsonValue)log.MessageId : BsonNull.Value },
                { "userId", log.UserId != null ? (BsonValue)log.UserId : BsonNull.Value },
                { "providerId", log.ProviderId },
                { "providerName", log.ProviderName },
                { "modelId", log.ModelId },
                { "modelName", log.ModelName },
                { "modelVersion", log.ModelVersion },
                { "systemMessage", log.SystemMessage != null ? (BsonValue)log.SystemMessage : BsonNull.Value },
                { "chatOptionMarkdown", log.ChatOptionMarkdown != null ? (BsonValue)log.ChatOptionMarkdown : BsonNull.Value },
                { "conversationProfileMarkdown", log.ConversationProfileMarkdown != null ? (BsonValue)log.ConversationProfileMarkdown : BsonNull.Value },
                { "userMessage", log.UserMessage != null ? (BsonValue)log.UserMessage : BsonNull.Value },
                { "messageType", log.MessageType.ToString() },
                { "parentLogId", log.ParentLogId != null ? (BsonValue)log.ParentLogId : BsonNull.Value },
                { "chatMessageLogRefId", log.ChatMessageLogRefId != null ? (BsonValue)log.ChatMessageLogRefId : BsonNull.Value },
                { "isSuccessful", log.IsSuccessful },
                { "resultContent", log.ResultContent != null ? (BsonValue)log.ResultContent : BsonNull.Value },
                { "errorMessage", log.ErrorMessage != null ? (BsonValue)log.ErrorMessage : BsonNull.Value },
                { "inputTokens", log.InputTokens != null ? (BsonValue)log.InputTokens : BsonNull.Value },
                { "outputTokens", log.OutputTokens != null ? (BsonValue)log.OutputTokens : BsonNull.Value },
                { "totalTokens", log.TotalTokens != null ? (BsonValue)log.TotalTokens : BsonNull.Value },
                { "executionDurationMs", log.ExecutionDurationMs },
                { "createdAt", log.CreatedAt },
                { "rawBodyResponse", log.RawBodyResponse != null ? (BsonValue)log.RawBodyResponse : BsonNull.Value },
                { "rawBodyRequest", log.RawBodyRequest != null ? (BsonValue)log.RawBodyRequest : BsonNull.Value }
            };
        }
    }
}

