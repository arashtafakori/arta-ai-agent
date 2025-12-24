using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoChatOptionRepository : MongoRepositoryBase, IChatOptionRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoChatOptionRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("chat_options");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysName = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("chat_options").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysName, new CreateIndexOptions { Unique = true }));
            
            var indexKeysUserId = Builders<BsonDocument>.IndexKeys.Ascending("userid");
            _database.GetCollection<BsonDocument>("chat_options").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysUserId));
        }

        public IEnumerable<ChatOption> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .ToList()
                .Select(MapToDomain);
        }

        public ChatOption? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(ChatOption chatOption)
        {
            var doc = new BsonDocument
            {
                { "_id", chatOption.Id },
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
            var filter = Builders<BsonDocument>.Filter.Eq("_id", chatOption.Id);
            _collection.DeleteOne(filter);
        }

        public void Update(ChatOption chatOption)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", chatOption.Id);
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
                doc["userid"].AsString,
                doc["name"].AsString,
                doc["enabled"].AsBoolean,
                doc["protected"].AsBoolean,
                doc["payloadjson"].AsString,
                doc.Contains("description") ? doc["description"].AsString : null,
                doc["updatedat"].ToUniversalTime()
            );
        }
    }
}

