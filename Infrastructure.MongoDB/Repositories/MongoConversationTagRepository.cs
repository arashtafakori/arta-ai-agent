using System;
using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoConversationTagRepository : MongoRepositoryBase, IConversationTagRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoConversationTagRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("conversation_tags");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var keys = Builders<BsonDocument>.IndexKeys
                .Ascending("entityName")
                .Ascending("tagType")
                .Ascending("tagName");

            var indexModel = new CreateIndexModel<BsonDocument>(
                keys,
                new CreateIndexOptions { Unique = true });

            _database.GetCollection<BsonDocument>("conversation_tags")
                .Indexes
                .CreateOne(indexModel);
        }

        public ConversationTag? GetById(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public ConversationTag? GetByComposite(string entityName, string tagType, string tagName)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("entityName", entityName),
                Builders<BsonDocument>.Filter.Eq("tagType", tagType),
                Builders<BsonDocument>.Filter.Eq("tagName", tagName));

            var doc = _collection.Find(filter).FirstOrDefault();
            return doc == null ? null : MapToDomain(doc);
        }

        public IEnumerable<ConversationTag> GetForScope(string entityName, string tagType)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("entityName", entityName),
                Builders<BsonDocument>.Filter.Eq("tagType", tagType));

            return _collection.Find(filter)
                .Sort(Builders<BsonDocument>.Sort.Ascending("tagName"))
                .ToList()
                .Select(MapToDomain);
        }

        public IEnumerable<ConversationTag> Search(string entityName, string tagType, string query, int? limit = null)
        {
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("entityName", entityName),
                Builders<BsonDocument>.Filter.Eq("tagType", tagType),
                Builders<BsonDocument>.Filter.Regex("tagName", new BsonRegularExpression(query, "i")));

            var find = _collection.Find(filter).Sort(Builders<BsonDocument>.Sort.Ascending("tagName"));

            if (limit.HasValue)
            {
                find = find.Limit(limit.Value);
            }

            return find.ToList().Select(MapToDomain);
        }

        public void Add(ConversationTag tag)
        {
            var doc = new BsonDocument
            {
                { "_id", tag.Id },
                { "entityName", tag.EntityName },
                { "tagType", tag.TagType },
                { "tagName", tag.TagName },
                { "versionId", tag.VersionId },
                { "updatedAt", tag.UpdatedAt }
            };

            _collection.InsertOne(doc);
        }

        public void Update(ConversationTag tag)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", tag.Id);
            var update = Builders<BsonDocument>.Update
                .Set("entityName", tag.EntityName)
                .Set("tagType", tag.TagType)
                .Set("tagName", tag.TagName)
                .Set("versionId", tag.VersionId)
                .Set("updatedAt", tag.UpdatedAt);

            _collection.UpdateOne(filter, update);
        }

        public void Remove(ConversationTag tag)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", tag.Id);
            _collection.DeleteOne(filter);
        }

        public void Clear()
        {
            _database.DropCollection("conversation_tags");
            EnsureIndexes();
        }

        private static ConversationTag MapToDomain(BsonDocument doc)
        {
            return new ConversationTag(
                doc["_id"].AsString,
                doc.Contains("entityName") && !doc["entityName"].IsBsonNull ? doc["entityName"].AsString : string.Empty,
                doc.Contains("tagType") && !doc["tagType"].IsBsonNull ? doc["tagType"].AsString : string.Empty,
                doc.Contains("tagName") && !doc["tagName"].IsBsonNull ? doc["tagName"].AsString : string.Empty,
                doc.Contains("versionId") && !doc["versionId"].IsBsonNull ? doc["versionId"].AsString : string.Empty,
                doc.Contains("updatedAt") && !doc["updatedAt"].IsBsonNull ? doc["updatedAt"].ToUniversalTime() : DateTime.MinValue
            );
        }
    }
}


