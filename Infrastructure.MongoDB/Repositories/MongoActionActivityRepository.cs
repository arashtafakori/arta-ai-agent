using Application.Actions;
using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionActivityRepository : MongoRepositoryBase, IActionActivityRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionActivityRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_activities");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActionId = Builders<BsonDocument>.IndexKeys.Ascending("actionId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActionId));

            var indexKeysChatSessionId = Builders<BsonDocument>.IndexKeys.Ascending("chatSessionId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysChatSessionId));
        }

        public async Task<ActionActivity?> GetByIdAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task<IEnumerable<ActionActivity>> GetByActionIdAsync(string actionId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionId", actionId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ActionActivity activity)
        {
            var doc = new BsonDocument
            {
                { "_id", activity.Id },
                { "actionId", activity.ActionId },
                { "chatSessionId", activity.ChatSessionId },
                { "executionPlan", activity.ExecutionPlan != null ? (BsonValue)activity.ExecutionPlan : BsonNull.Value },
                { "status", activity.Status },
                { "createdAt", activity.CreatedAt },
                { "updatedAt", activity.UpdatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ActionActivity activity)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", activity.Id);
            var update = Builders<BsonDocument>.Update
                .Set("status", activity.Status)
                .Set("updatedAt", activity.UpdatedAt)
                .Set("executionPlan", activity.ExecutionPlan != null ? (BsonValue)activity.ExecutionPlan : BsonNull.Value);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static ActionActivity MapToDomain(BsonDocument doc)
        {
            return new ActionActivity(
                id: doc["_id"].AsString,
                actionId: doc["actionId"].AsString,
                chatSessionId: doc["chatSessionId"].AsString,
                executionPlan: doc.Contains("executionPlan") && !doc["executionPlan"].IsBsonNull ? doc["executionPlan"].AsString : null,
                status: doc["status"].AsString,
                createdAt: doc["createdAt"].ToUniversalTime(),
                updatedAt: doc["updatedAt"].ToUniversalTime()
            );
        }
    }
}

