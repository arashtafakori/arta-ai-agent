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
    public class MongoActionActivityLogRepository : MongoRepositoryBase, IActionActivityLogRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionActivityLogRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_activity_logs");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActivityId = Builders<BsonDocument>.IndexKeys.Ascending("actionActivityId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActivityId));
        }

        public async Task<IEnumerable<ActionActivityLog>> GetByActivityIdAsync(string activityId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionActivityId", activityId);
            var docs = await _collection.Find(filter).ToListAsync();
            return docs.Select(MapToDomain);
        }

        public async Task AddAsync(ActionActivityLog log)
        {
            var doc = new BsonDocument
            {
                { "_id", log.Id },
                { "actionActivityId", log.ActionActivityId },
                { "log", log.Log != null ? (BsonValue)log.Log : BsonNull.Value },
                { "createdAt", log.CreatedAt }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task DeleteByActivityIdAsync(string activityId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionActivityId", activityId);
            await _collection.DeleteManyAsync(filter);
        }

        private static ActionActivityLog MapToDomain(BsonDocument doc)
        {
            return new ActionActivityLog(
                id: doc["_id"].AsString,
                actionActivityId: doc["actionActivityId"].AsString,
                log: doc.Contains("log") && !doc["log"].IsBsonNull ? doc["log"].AsString : null,
                createdAt: doc["createdAt"].ToUniversalTime()
            );
        }
    }
}

