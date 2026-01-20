using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatOptionRepository : MongoRepositoryBase, IChatOptionRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly ICurrentUserService _currentUserService;

        public MongoChatOptionRepository(string connectionString, ICurrentUserService currentUserService) : base(connectionString)
        {
            _currentUserService = currentUserService;
            _collection = _database.GetCollection<BsonDocument>("chat_options");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysName = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("chat_options").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysName, new CreateIndexOptions { Unique = false }));
            
            var indexKeysUserId = Builders<BsonDocument>.IndexKeys.Ascending("userid");
            _database.GetCollection<BsonDocument>("chat_options").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysUserId));

            var indexKeysProfile = Builders<BsonDocument>.IndexKeys.Ascending("profile");
            _database.GetCollection<BsonDocument>("chat_options").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysProfile));
        }

        public IEnumerable<ChatOption> GetAll()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.Eq("profile", profile);
            return _collection.Find(filter)
                .ToList()
                .Select(MapToDomain);
        }

        public ChatOption? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<ChatOption?> GetByIdAsync(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(ChatOption chatOption)
        {
            var doc = new BsonDocument
            {
                { "_id", chatOption.Id },
                { "profile", chatOption.Profile },
                { "userid", chatOption.UserId },
                { "name", chatOption.Name },
                { "enabled", chatOption.Enabled },
                { "protected", chatOption.Protected },
                { "description", chatOption.Description },
                { "payloadjson", chatOption.PayloadJson },
                { "updatedat", chatOption.UpdatedAt }
            };
            _collection.InsertOne(doc);
        }

        public void Remove(ChatOption chatOption)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatOption.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            _collection.DeleteOne(filter);
        }

        public void Update(ChatOption chatOption)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("_id", chatOption.Id),
                Builders<BsonDocument>.Filter.Eq("profile", profile)
            );
            var update = Builders<BsonDocument>.Update
                .Set("name", chatOption.Name)
                .Set("enabled", chatOption.Enabled)
                .Set("protected", chatOption.Protected)
                .Set("description", chatOption.Description)
                .Set("payloadjson", chatOption.PayloadJson)
                .Set("updatedat", chatOption.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        private static ChatOption MapToDomain(BsonDocument doc)
        {
            return new ChatOption(
                doc["_id"].AsString,
                doc.Contains("profile") && !doc["profile"].IsBsonNull ? doc["profile"].AsString : string.Empty,
                doc["userid"].AsString,
                doc["name"].AsString,
                doc["enabled"].AsBoolean,
                doc["protected"].AsBoolean,
                doc["payloadjson"].AsString,
                doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                doc["updatedat"].ToUniversalTime()
            );
        }
    }
}


