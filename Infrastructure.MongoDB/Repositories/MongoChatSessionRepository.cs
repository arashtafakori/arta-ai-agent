using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatSessionRepository : MongoRepositoryBase, IChatSessionRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly ICurrentUserService _currentUserService;

        public MongoChatSessionRepository(string connectionString, ICurrentUserService currentUserService) : base(connectionString)
        {
            _currentUserService = currentUserService;
            _collection = _database.GetCollection<BsonDocument>("chat_sessions");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var collection = _database.GetCollection<BsonDocument>("chat_sessions");
            var indexKeysUserId = Builders<BsonDocument>.IndexKeys.Ascending("userId");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysUserId, new CreateIndexOptions { Unique = false }));

            var indexKeysCreatedAt = Builders<BsonDocument>.IndexKeys.Descending("createdAt");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysCreatedAt, new CreateIndexOptions { Unique = false }));

            var indexKeysProfile = Builders<BsonDocument>.IndexKeys.Ascending("profile");
            collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysProfile));
        }

        public IEnumerable<ChatSession> GetAll(bool includeActionSessions = false)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filters = new List<FilterDefinition<BsonDocument>>
            {
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            };

            if (!includeActionSessions)
            {
                filters.Add(Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("isActionSession", false),
                    Builders<BsonDocument>.Filter.Exists("isActionSession", false)
                ));
            }

            var filter = Builders<BsonDocument>.Filter.And(filters);
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Descending("createdAt"))
                .ToList()
                .Select(doc => MapToDomain(doc, GetMessagesForSession(doc["_id"].AsString, profile)));
        }

        public IEnumerable<ChatSession> GetByUserId(string userId, bool includeActionSessions = false)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filters = new List<FilterDefinition<BsonDocument>>
            {
                Builders<BsonDocument>.Filter.Eq("userId", userId),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            };

            if (!includeActionSessions)
            {
                filters.Add(Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("isActionSession", false),
                    Builders<BsonDocument>.Filter.Exists("isActionSession", false)
                ));
            }

            var filter = Builders<BsonDocument>.Filter.And(filters);
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Descending("createdAt"))
                .ToList()
                .Select(doc => MapToDomain(doc, GetMessagesForSession(doc["_id"].AsString, profile)));
        }

        public ChatSession? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc, GetMessagesForSession(id, profile));
        }

        private IEnumerable<ChatMessage> GetMessagesForSession(string sessionId, string profile)
        {
            var messagesCollection = _database.GetCollection<BsonDocument>("chat_messages");
            var filter = Builders<BsonDocument>.Filter.Eq("chatSessionId", sessionId);
            return messagesCollection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("sentAt"))
                .ToList()
                .Select(doc => new ChatMessage(
                    id: doc["_id"].AsString,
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
                ));
        }

        public void Add(ChatSession chatSession)
        {
            var doc = new BsonDocument
            {
                { "_id", chatSession.Id },
                { "profile", chatSession.Profile },
                { "userId", chatSession.UserId },
                { "chatId", chatSession.ChatId != null ? (BsonValue)chatSession.ChatId : BsonNull.Value },
                { "title", chatSession.Title != null ? (BsonValue)chatSession.Title : BsonNull.Value },
                { "lastSummary", chatSession.LastSummary != null ? (BsonValue)chatSession.LastSummary : BsonNull.Value },
                { "isPinned", chatSession.IsPinned },
                { "isTemporaryChat", chatSession.IsTemporaryChat },
                { "isActionSession", chatSession.IsActionSession },
                { "versionId", chatSession.VersionId },
                { "updatedAt", chatSession.UpdatedAt },
                { "createdAt", chatSession.CreatedAt }
            };
            _collection.InsertOne(doc);

            // Also add messages if any
            if (chatSession.Messages.Any())
            {
                var messagesCollection = _database.GetCollection<BsonDocument>("chat_messages");
                var messageDocs = chatSession.Messages.Select(m => new BsonDocument
                {
                    { "_id", m.Id },
                    { "userId", m.UserId },
                    { "chatSessionId", m.ChatSessionId },
                    { "sender", m.Sender.ToString() },
                    { "content", m.Content },
                    { "sentAt", m.SentAt },
                    { "isError", m.IsError },
                    { "errorDetails", m.ErrorDetails != null ? (BsonValue)m.ErrorDetails : BsonNull.Value },
                    { "logId", m.LogId != null ? (BsonValue)m.LogId : BsonNull.Value },
                    { "versionId", m.VersionId },
                    { "updatedAt", m.UpdatedAt }
                });
                messagesCollection.InsertMany(messageDocs);
            }
        }

        public void Remove(ChatSession chatSession)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatSession.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteOne(filter);
            
            // Also remove messages
            var messagesCollection = _database.GetCollection<BsonDocument>("chat_messages");
            var messageFilter = Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSession.Id);
            messagesCollection.DeleteMany(messageFilter);

            // Also remove message logs
            var logsCollection = _database.GetCollection<BsonDocument>("chat_message_logs");
            var logsFilter = Builders<BsonDocument>.Filter.Eq("chatSessionId", chatSession.Id);
            logsCollection.DeleteMany(logsFilter);
        }

        public void UpdateInfo(ChatSession chatSession)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatSession.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var update = Builders<BsonDocument>.Update
                .Set("title", chatSession.Title != null ? (BsonValue)chatSession.Title : BsonNull.Value)
                .Set("lastSummary", chatSession.LastSummary != null ? (BsonValue)chatSession.LastSummary : BsonNull.Value)
                .Set("isPinned", chatSession.IsPinned)
                .Set("isTemporaryChat", chatSession.IsTemporaryChat)
                .Set("isActionSession", chatSession.IsActionSession)
                .Set("versionId", chatSession.VersionId)
                .Set("updatedAt", chatSession.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        public void Clear()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.Eq("profile", profile);
            _collection.DeleteMany(filter);

            var messagesCollection = _database.GetCollection<BsonDocument>("chat_messages");
            messagesCollection.DeleteMany(filter);

            var logsCollection = _database.GetCollection<BsonDocument>("chat_message_logs");
            logsCollection.DeleteMany(filter);
        }

        private static ChatSession MapToDomain(BsonDocument doc, IEnumerable<ChatMessage>? messages = null)
        {
            return new ChatSession(
                id: doc["_id"].AsString,
                profile: doc.Contains("profile") && !doc["profile"].IsBsonNull ? doc["profile"].AsString : string.Empty,
                userId: doc["userId"].AsString,
                chatId: doc.Contains("chatId") && !doc["chatId"].IsBsonNull ? doc["chatId"].AsString : null,
                title: doc.Contains("title") && !doc["title"].IsBsonNull ? doc["title"].AsString : null,
                lastSummary: doc.Contains("lastSummary") && !doc["lastSummary"].IsBsonNull ? doc["lastSummary"].AsString : null,
                isPinned: doc.Contains("isPinned") && !doc["isPinned"].IsBsonNull ? doc["isPinned"].AsBoolean : false,
                isTemporaryChat: doc.Contains("isTemporaryChat") && !doc["isTemporaryChat"].IsBsonNull ? doc["isTemporaryChat"].AsBoolean : false,
                isActionSession: doc.Contains("isActionSession") && !doc["isActionSession"].IsBsonNull ? doc["isActionSession"].AsBoolean : false,
                versionId: doc["versionId"].AsString,
                updatedAt: doc["updatedAt"].ToUniversalTime(),
                createdAt: doc["createdAt"].ToUniversalTime(),
                messages: messages
            );
        }
    }
}

