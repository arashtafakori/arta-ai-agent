using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoConversationProfileRepository : MongoRepositoryBase, IConversationProfileRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly ICurrentUserService _currentUserService;

        public MongoConversationProfileRepository(string connectionString, ICurrentUserService currentUserService) : base(connectionString)
        {
            _currentUserService = currentUserService;
            _collection = _database.GetCollection<BsonDocument>("conversation_profiles");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            // Create a index on the name field (no longer unique across profiles)
            var nameIndex = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("conversation_profiles").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(nameIndex, new CreateIndexOptions { Unique = false }));
            
            // Index userId for faster queries
            var userIdIndex = Builders<BsonDocument>.IndexKeys.Ascending("userId");
            _database.GetCollection<BsonDocument>("conversation_profiles").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(userIdIndex));

            var profileIndex = Builders<BsonDocument>.IndexKeys.Ascending("profile");
            _database.GetCollection<BsonDocument>("conversation_profiles").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(profileIndex));
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.Eq("profile", profile);
            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Descending("updatedAt"))
                .ToList()
                .Select(MapToDomain);
        }

        public ConversationProfile? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<ConversationProfile?> GetByIdAsync(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(ConversationProfile profile)
        {
            var doc = new BsonDocument
            {
                { "_id", profile.Id },
                { "profile", profile.Profile },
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
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", profile.Id),
                Builders<BsonDocument>.Filter.Eq("profile", currentProfile)
            );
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
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", profile.Id),
                Builders<BsonDocument>.Filter.Eq("profile", currentProfile)
            );
            _collection.DeleteOne(filter);
        }

        public void Clear()
        {
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.Eq("profile", currentProfile);
            _collection.DeleteMany(filter);
        }

        private static ConversationProfile MapToDomain(BsonDocument doc)
        {
            var id = doc["_id"].AsString;
            var profile = doc.Contains("profile") && !doc["profile"].IsBsonNull ? doc["profile"].AsString : string.Empty;
            var userId = doc.Contains("userId") && !doc["userId"].IsBsonNull ? doc["userId"].AsString : string.Empty;
            var name = doc.Contains("name") && !doc["name"].IsBsonNull ? doc["name"].AsString : $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";
            var enabled = doc.Contains("enabled") && !doc["enabled"].IsBsonNull ? doc["enabled"].AsBoolean : true;
            var description = doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : string.Empty;
            var payloadJson = doc.Contains("payloadJson") && !doc["payloadJson"].IsBsonNull ? doc["payloadJson"].AsString : "{}";
            var updatedAt = doc.Contains("updatedAt") && !doc["updatedAt"].IsBsonNull ? doc["updatedAt"].ToUniversalTime() : DateTime.MinValue;

            return new ConversationProfile(id, profile, userId, name, enabled, payloadJson, description, updatedAt);
        }
    }
}
