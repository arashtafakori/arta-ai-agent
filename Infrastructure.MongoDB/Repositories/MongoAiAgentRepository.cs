using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoAiAgentRepository : MongoRepositoryBase, IAiAgentRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoAiAgentRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("ai_agents");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysName = Builders<BsonDocument>.IndexKeys.Ascending("name");
            _database.GetCollection<BsonDocument>("ai_agents").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysName, new CreateIndexOptions { Unique = true }));
            
            var indexKeysOrder = Builders<BsonDocument>.IndexKeys.Ascending("order");
            _database.GetCollection<BsonDocument>("ai_agents").Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysOrder, new CreateIndexOptions { Unique = false }));
        }

        public IEnumerable<AiAgent> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .Sort(Builders<BsonDocument>.Sort.Ascending("order"))
                .ToList()
                .Select(MapToDomain);
        }

        public AiAgent? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public AiAgent? GetByName(string name)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("name", name);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public void Add(AiAgent aiAgent)
        {
            var doc = new BsonDocument
            {
                { "_id", aiAgent.Id },
                { "service", aiAgent.Service },
                { "name", aiAgent.Name },
                { "configuration", aiAgent.Configuration != null ? BsonDocument.Parse(aiAgent.Configuration) : BsonNull.Value },
                { "isenabled", aiAgent.IsEnabled },
                { "order", aiAgent.Order },
                { "versionid", aiAgent.VersionId },
                { "updatedat", aiAgent.UpdatedAt }
            };
            _collection.InsertOne(doc);
        }

        public void Remove(AiAgent aiAgent)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", aiAgent.Id);
            _collection.DeleteOne(filter);
        }

        public void UpdateInfo(AiAgent aiAgent)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", aiAgent.Id);
            var update = Builders<BsonDocument>.Update
                .Set("service", aiAgent.Service)
                .Set("name", aiAgent.Name)
                .Set("configuration", aiAgent.Configuration != null ? (BsonValue)BsonDocument.Parse(aiAgent.Configuration) : BsonNull.Value)
                .Set("isenabled", aiAgent.IsEnabled)
                .Set("order", aiAgent.Order)
                .Set("versionid", aiAgent.VersionId)
                .Set("updatedat", aiAgent.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        public void Clear()
        {
            _database.DropCollection("ai_agents");
            EnsureIndexes();
        }

        private static AiAgent MapToDomain(BsonDocument doc)
        {
            return new AiAgent(
                doc["_id"].AsString,
                doc.Contains("service") && !doc["service"].IsBsonNull ? doc["service"].AsString : string.Empty,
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
