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
            // Create a unique index on the name field
            var nameIndex = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("conversation_profiles").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(nameIndex, new CreateIndexOptions { Unique = true }));
            
            // Index userId for faster queries
            var userIdIndex = Builders<BsonDocument>.IndexKeys.Ascending("userId");
            _database.GetCollection<BsonDocument>("conversation_profiles").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(userIdIndex));
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .Sort(Builders<BsonDocument>.Sort.Descending("updatedAt"))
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
                { "userId", profile.UserId },
                { "name", profile.Name },
                { "enabled", profile.Enabled },
                { "description", profile.Description },
                { "payloadJson", profile.PayloadJson },
                { "updatedAt", profile.UpdatedAt }
            };

            _collection.InsertOne(doc);
        }

        public void Update(ConversationProfile profile)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", profile.Id);
            var update = Builders<BsonDocument>.Update
                .Set("userId", profile.UserId)
                .Set("name", profile.Name)
                .Set("enabled", profile.Enabled)
                .Set("description", profile.Description)
                .Set("payloadJson", profile.PayloadJson)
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
            var userId = doc.Contains("userId") && !doc["userId"].IsBsonNull ? doc["userId"].AsString : string.Empty;
            var name = doc.Contains("name") && !doc["name"].IsBsonNull ? doc["name"].AsString : $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";
            var enabled = doc.Contains("enabled") && !doc["enabled"].IsBsonNull ? doc["enabled"].AsBoolean : true;
            var description = doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : string.Empty;
            var payloadJson = doc.Contains("payloadJson") && !doc["payloadJson"].IsBsonNull ? doc["payloadJson"].AsString : "{}";
            var updatedAt = doc.Contains("updatedAt") && !doc["updatedAt"].IsBsonNull ? doc["updatedAt"].ToUniversalTime() : DateTime.MinValue;

            return new ConversationProfile(id, userId, name, enabled, payloadJson, description, updatedAt);
        }
    }
}
