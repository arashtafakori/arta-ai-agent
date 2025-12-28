using Application.Actions;
using Artasoft.ActionFramework.Application;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionRepository : MongoRepositoryBase, IActionRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("actions");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActionType = Builders<BsonDocument>.IndexKeys.Ascending("actionType");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionType));
        }

        public async Task<Artasoft.ActionFramework.Domain.Action?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<Artasoft.ActionFramework.Domain.Action>> GetAllAsync()
        {
            var docs = await _collection.Find(new BsonDocument()).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(Artasoft.ActionFramework.Domain. Action action)
        {
            var doc = new BsonDocument
            {
                { "_id", action.Id },
                { "title", action.Title },
                { "description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value },
                { "actionType", action.ActionType },
                { "maxAttemptsPerCycle", action.MaxAttemptsPerCycle },
                { "continueOnSuccess", action.ContinueOnSuccess },
                { "isInfinite", action.IsInfinite },
                { "targetCycleCount", action.TargetCycleCount },
                { "profile", action.Profile },
                { "parameters", action.Parameters != null ? (BsonValue)action.Parameters : BsonNull.Value }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", action.Id);
            var update = Builders<BsonDocument>.Update
                .Set("title", action.Title)
                .Set("description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value)
                .Set("actionType", action.ActionType)
                .Set("maxAttemptsPerCycle", action.MaxAttemptsPerCycle)
                .Set("continueOnSuccess", action.ContinueOnSuccess)
                .Set("isInfinite", action.IsInfinite)
                .Set("targetCycleCount", action.TargetCycleCount)
                .Set("profile", action.Profile)
                .Set("parameters", action.Parameters != null ? (BsonValue)action.Parameters : BsonNull.Value);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static Artasoft.ActionFramework.Domain.Action MapToDomain(BsonDocument doc)
        {
            return new Artasoft.ActionFramework.Domain.Action(
                id: doc["_id"].AsString,
                title: doc["title"].AsString,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                actionType: doc["actionType"].AsString,
                maxAttemptsPerCycle: doc["maxAttemptsPerCycle"].AsInt32,
                continueOnSuccess: doc["continueOnSuccess"].AsBoolean,
                isInfinite: doc["isInfinite"].AsBoolean,
                targetCycleCount: doc["targetCycleCount"].AsInt32,
                profile: doc["profile"].AsString,
                parameters: doc.Contains("parameters") && !doc["parameters"].IsBsonNull ? doc["parameters"].AsString : null
            );
        }
    }
}

