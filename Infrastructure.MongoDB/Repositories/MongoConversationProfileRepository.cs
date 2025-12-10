using System;
using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoConversationProfileRepository : MongoRepositoryBase, IConversationProfileRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoConversationProfileRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("conversation_profiles");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var titleIndex = Builders<BsonDocument>.IndexKeys.Ascending("title");
            _database.GetCollection<BsonDocument>("conversation_profiles")
                .Indexes
                .CreateOne(new CreateIndexModel<BsonDocument>(titleIndex, new CreateIndexOptions { Unique = false }));
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .Sort(Builders<BsonDocument>.Sort.Ascending("title"))
                .ToList()
                .Select(MapToDomain);
        }

        public ConversationProfile? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(ConversationProfile profile)
        {
            var doc = new BsonDocument
            {
                { "_id", profile.Id },
                { "title", profile.Title },
                { "profileVersion", profile.ProfileVersion },
                { "isEnabled", profile.IsEnabled },
                { "userId", profile.UserId },
                { "payloadJson", profile.PayloadJson },
                { "versionId", profile.VersionId },
                { "updatedAt", profile.UpdatedAt }
            };

            _collection.InsertOne(doc);
        }

        public void Update(ConversationProfile profile)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", profile.Id);
            var update = Builders<BsonDocument>.Update
                .Set("title", profile.Title)
                .Set("profileVersion", profile.ProfileVersion)
                .Set("isEnabled", profile.IsEnabled)
                .Set("userId", profile.UserId)
                .Set("payloadJson", profile.PayloadJson)
                .Set("versionId", profile.VersionId)
                .Set("updatedAt", profile.UpdatedAt);

            _collection.UpdateOne(filter, update);
        }

        public void Remove(ConversationProfile profile)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", profile.Id);
            _collection.DeleteOne(filter);
        }

        public void Clear()
        {
            _database.DropCollection("conversation_profiles");
            EnsureIndexes();
        }

        private static ConversationProfile MapToDomain(BsonDocument doc)
        {
            var id = doc["_id"].AsString;
            var title = doc.Contains("title") && !doc["title"].IsBsonNull ? doc["title"].AsString : string.Empty;
            var profileVersion = doc.Contains("profileVersion") && !doc["profileVersion"].IsBsonNull ? doc["profileVersion"].AsInt32 : 1;
            var isEnabled = doc.Contains("isEnabled") && !doc["isEnabled"].IsBsonNull && doc["isEnabled"].ToBoolean();
            var userId = doc.Contains("userId") && !doc["userId"].IsBsonNull ? doc["userId"].AsString : string.Empty;
            var payloadJson = doc.Contains("payloadJson") && !doc["payloadJson"].IsBsonNull ? doc["payloadJson"].AsString : "{}";
            var versionId = doc.Contains("versionId") && !doc["versionId"].IsBsonNull ? doc["versionId"].AsString : string.Empty;
            var updatedAt = doc.Contains("updatedAt") && !doc["updatedAt"].IsBsonNull ? doc["updatedAt"].ToUniversalTime() : DateTime.MinValue;

            return new ConversationProfile(id, title, profileVersion, isEnabled, userId, payloadJson, versionId, updatedAt);
        }
    }
}


