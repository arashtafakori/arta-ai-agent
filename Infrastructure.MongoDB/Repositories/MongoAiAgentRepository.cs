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
        }

        public IEnumerable<AiAgent> GetAll()
        {
            return _collection.Find(new BsonDocument())
                .Sort(Builders<BsonDocument>.Sort.Ascending("name"))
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
                { "type", aiAgent.Type },
                { "name", aiAgent.Name },
                { "configuration", aiAgent.Configuration != null ? (BsonValue)BsonDocument.Parse(aiAgent.Configuration) : BsonNull.Value },
                { "isenabled", aiAgent.IsEnabled },
                { "versionid", (BsonValue)aiAgent.VersionId ?? BsonNull.Value },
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
                .Set("type", aiAgent.Type)
                .Set("name", aiAgent.Name)
                .Set("configuration", aiAgent.Configuration != null ? (BsonValue)BsonDocument.Parse(aiAgent.Configuration) : BsonNull.Value)
                .Set("isenabled", aiAgent.IsEnabled)
                .Set("versionid", (BsonValue)aiAgent.VersionId ?? BsonNull.Value)
                .Set("updatedat", aiAgent.UpdatedAt);
            
            _collection.UpdateOne(filter, update);
        }

        public void Clear()
        {
            _database.DropCollection("ai_agents");
            // Re-create collection and indexes after drop if needed, or just let next insert handle it (but indexes need recreation)
            // However, simplest is to delete all documents if we want to keep the collection/indexes, 
            // OR drop and recreate. Let's drop and recreate to be clean.
            // Actually, just deleting all documents is safer if we want to preserve other options, but Drop is faster.
            // Let's stick to Drop + EnsureIndexes like the reference implementation.
            // Reference implementation:
            // _database.DropCollection("chronicle_snapshots");
            // _database.CreateCollection("chronicle_snapshots");
            // EnsureIndexes();
            
            _database.DropCollection("ai_agents");
            // _database.CreateCollection("ai_agents"); // Not strictly necessary as InsertOne creates it, but good for EnsureIndexes immediately
            EnsureIndexes();
        }

        private static AiAgent MapToDomain(BsonDocument doc)
        {
            return new AiAgent(
                doc["_id"].AsString,
                doc.Contains("type") && !doc["type"].IsBsonNull ? doc["type"].AsString : string.Empty,
                doc["name"].AsString,
                doc.Contains("configuration") && !doc["configuration"].IsBsonNull ? doc["configuration"].ToJson() : null,
                doc.Contains("isenabled") && !doc["isenabled"].IsBsonNull ? doc["isenabled"].AsBoolean : true,
                doc.Contains("versionid") && !doc["versionid"].IsBsonNull ? doc["versionid"].AsString : string.Empty,
                doc.Contains("updatedat") && !doc["updatedat"].IsBsonNull ? doc["updatedat"].ToUniversalTime() : DateTime.MinValue
            );
        }
    }
}
