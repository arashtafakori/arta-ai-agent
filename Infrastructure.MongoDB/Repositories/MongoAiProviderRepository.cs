using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoAiProviderRepository : MongoRepositoryBase, IAiProviderRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoAiProviderRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("ai_providers");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysName = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("ai_providers").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysName, new CreateIndexOptions { Unique = true }));
            
            var indexKeysOrder = Builders<BsonDocument>.IndexKeys.Ascending("order");
            _database.GetCollection<BsonDocument>("ai_providers").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysOrder, new CreateIndexOptions { Unique = false }));
        }

        public IEnumerable<AiProvider> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .Sort(Builders<BsonDocument>.Sort.Ascending("order"))
                .ToList()
                .Select(MapToDomain);
        }

        public AiProvider? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public AiProvider? GetByName(string name)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("name", name);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(AiProvider aiProvider)
        {
            var doc = new BsonDocument
            {
                { "_id", aiProvider.Id },
                { "provider", aiProvider.Provider },
                { "name", aiProvider.Name },
                { "configuration", aiProvider.Configuration != null ? BsonDocument.Parse(aiProvider.Configuration) : BsonNull.Value },
                { "isenabled", aiProvider.IsEnabled },
                { "order", aiProvider.Order },
                { "versionid", aiProvider.VersionId },
                { "updatedat", aiProvider.UpdatedAt }
            };
            _collection.InsertOne(doc);
        }

        public void Remove(AiProvider aiProvider)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", aiProvider.Id);
            _collection.DeleteOne(filter);
        }

        public void UpdateInfo(AiProvider aiProvider)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", aiProvider.Id);
            var update = Builders<BsonDocument>.Update
                .Set("provider", aiProvider.Provider)
                .Set("name", aiProvider.Name)
                .Set("configuration", aiProvider.Configuration != null ? (BsonValue)BsonDocument.Parse(aiProvider.Configuration) : BsonNull.Value)
                .Set("isenabled", aiProvider.IsEnabled)
                .Set("order", aiProvider.Order)
                .Set("versionid", aiProvider.VersionId)
                .Set("updatedat", aiProvider.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        public void Clear()
        {
            _database.DropCollection("ai_providers");
            EnsureIndexes();
        }

        private static AiProvider MapToDomain(BsonDocument doc)
        {
            return new AiProvider(
                doc["_id"].AsString,
                doc.Contains("provider") && !doc["provider"].IsBsonNull ? doc["provider"].AsString : string.Empty,
                doc["name"].AsString,
                doc.Contains("configuration") && !doc["configuration"].IsBsonNull ? doc["configuration"].ToJson() : null,
                doc.Contains("isenabled") && !doc["isenabled"].IsBsonNull ? doc["isenabled"].AsBoolean : true,
                doc.Contains("order") && !doc["order"].IsBsonNull ? doc["order"].AsInt32 : 0,
                doc.Contains("versionid") && !doc["versionid"].IsBsonNull ? doc["versionid"].AsString : string.Empty,
                doc.Contains("updatedat") && !doc["updatedat"].IsBsonNull ? doc["updatedat"].ToUniversalTime() : DateTime.MinValue
            );
        }
    }
}
