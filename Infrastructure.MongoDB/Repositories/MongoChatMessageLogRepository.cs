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

        public MongoChatMessageLogRepository(string connectionString) : base(connectionString)
        {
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
        }

        public void Add(ChatMessageLog log)
        {
            var doc = MapToBson(log);
            _collection.InsertOne(doc);
        }

        public void Update(ChatMessageLog log)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", log.Id);
            var doc = MapToBson(log);
            _collection.ReplaceOne(filter, doc);
        }

        public ChatMessageLog? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public IEnumerable<ChatMessageLog> GetByChatSessionId(string chatSessionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSessionId);
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("createdAt"))
                .ToList()
                .Select(MapToDomain);
        }

        public IEnumerable<ChatMessageLog> GetByMessageId(string messageId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("messageId", messageId);
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("createdAt"))
                .ToList()
                .Select(MapToDomain);
        }

        private static ChatMessageLog MapToDomain(BsonDocument doc)
        {
            return new ChatMessageLog
            {
                Id = doc["_id"].AsString,
                ChatSessionId = doc["chatSessionId"].AsString,
                MessageId = doc.Contains("messageId") && !doc["messageId"].IsBsonNull ? doc["messageId"].AsString : null,
                UserId = doc.Contains("userId") && !doc["userId"].IsBsonNull ? doc["userId"].AsString : null,
                ProviderId = doc["providerId"].AsString,
                ProviderName = doc["providerName"].AsString,
                ModelId = doc["modelId"].AsString,
                ModelName = doc["modelName"].AsString,
                ModelVersion = doc["modelVersion"].AsString,
                ChatOptionMarkdown = doc.Contains("chatOptionMarkdown") && !doc["chatOptionMarkdown"].IsBsonNull ? doc["chatOptionMarkdown"].AsString : null,
                ConversationProfileMarkdown = doc.Contains("conversationProfileMarkdown") && !doc["conversationProfileMarkdown"].IsBsonNull ? doc["conversationProfileMarkdown"].AsString : null,
                UserMessage = doc.Contains("userMessage") && !doc["userMessage"].IsBsonNull ? doc["userMessage"].AsString : null,
                MessageType = Enum.Parse<LogMessageType>(doc["messageType"].AsString),
                ParentLogId = doc.Contains("parentLogId") && !doc["parentLogId"].IsBsonNull ? doc["parentLogId"].AsString : null,
                ChatMessageLogRefId = doc.Contains("chatMessageLogRefId") && !doc["chatMessageLogRefId"].IsBsonNull ? doc["chatMessageLogRefId"].AsString : null,
                IsSuccessful = doc["isSuccessful"].AsBoolean,
                ResultContent = doc.Contains("resultContent") && !doc["resultContent"].IsBsonNull ? doc["resultContent"].AsString : null,
                ErrorMessage = doc.Contains("errorMessage") && !doc["errorMessage"].IsBsonNull ? doc["errorMessage"].AsString : null,
                InputTokens = doc.Contains("inputTokens") && !doc["inputTokens"].IsBsonNull ? doc["inputTokens"].AsInt32 : null,
                OutputTokens = doc.Contains("outputTokens") && !doc["outputTokens"].IsBsonNull ? doc["outputTokens"].AsInt32 : null,
                TotalTokens = doc.Contains("totalTokens") && !doc["totalTokens"].IsBsonNull ? doc["totalTokens"].AsInt32 : null,
                ExecutionDurationMs = doc["executionDurationMs"].ToInt64(),
                CreatedAt = doc["createdAt"].ToUniversalTime(),
                RawJsonResponse = doc.Contains("rawJsonResponse") && !doc["rawJsonResponse"].IsBsonNull ? doc["rawJsonResponse"].AsString : null,
                RawJsonRequest = doc.Contains("rawJsonRequest") && !doc["rawJsonRequest"].IsBsonNull ? doc["rawJsonRequest"].AsString : null
            };
        }

        private static BsonDocument MapToBson(ChatMessageLog log)
        {
            return new BsonDocument
            {
                { "_id", log.Id },
                { "chatSessionId", log.ChatSessionId },
                { "messageId", log.MessageId != null ? (BsonValue)log.MessageId : BsonNull.Value },
                { "userId", log.UserId != null ? (BsonValue)log.UserId : BsonNull.Value },
                { "providerId", log.ProviderId },
                { "providerName", log.ProviderName },
                { "modelId", log.ModelId },
                { "modelName", log.ModelName },
                { "modelVersion", log.ModelVersion },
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
                { "rawJsonResponse", log.RawJsonResponse != null ? (BsonValue)log.RawJsonResponse : BsonNull.Value },
                { "rawJsonRequest", log.RawJsonRequest != null ? (BsonValue)log.RawJsonRequest : BsonNull.Value }
            };
        }
    }
}

