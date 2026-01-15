using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.MongoDB.Repositories
{
    public class MongoActionActivityReportRepository : MongoRepositoryBase, IActionActivityReportRepository
    {
        private readonly IMongoCollection<BsonDocument> _collection;

        public MongoActionActivityReportRepository(string connectionString) : base(connectionString)
        {
            _collection = _database.GetCollection<BsonDocument>("action_activity_reports");
            EnsureIndexes();
        }

        protected override void EnsureIndexes()
        {
            var indexKeysActivityId = Builders<BsonDocument>.IndexKeys.Ascending("actionActivityId");
            _collection.Indexes.CreateOne(new CreateIndexModel<BsonDocument>(indexKeysActivityId));
        }

        public async Task<ActionActivityReport?> GetByActivityIdAsync(string activityId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionActivityId", activityId);
            var doc = await _collection.Find(filter).FirstOrDefaultAsync();
            return doc == null ? null : MapToDomain(doc);
        }

        public async Task AddAsync(ActionActivityReport report)
        {
            var doc = MapToBson(report);
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(ActionActivityReport report)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", report.Id);
            var doc = MapToBson(report);
            await _collection.ReplaceOneAsync(filter, doc);
        }

        public async Task DeleteByActivityIdAsync(string activityId)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("actionActivityId", activityId);
            await _collection.DeleteManyAsync(filter);
        }

        private static BsonDocument MapToBson(ActionActivityReport report)
        {
            return new BsonDocument
            {
                { "_id", report.Id },
                { "actionId", report.ActionId },
                { "actionActivityId", report.ActionActivityId },
                { "summary", new BsonDocument
                    {
                        { "total", report.Summary.Total },
                        { "passed", report.Summary.Passed },
                        { "failed", report.Summary.Failed },
                        { "remained", report.Summary.Remained }
                    }
                },
                { "cycles", new BsonArray(report.Cycles.Select(c => new BsonDocument
                    {
                        { "cycleIndex", c.CycleIndex },
                        { "attemptNumber", c.AttemptNumber },
                        { "status", c.Status }
                    }))
                }
            };
        }

        private static ActionActivityReport MapToDomain(BsonDocument doc)
        {
            return new ActionActivityReport
            {
                Id = doc["_id"].AsString,
                ActionId = doc["actionId"].AsString,
                ActionActivityId = doc["actionActivityId"].AsString,
                Summary = new ActionReportSummary
                {
                    Total = doc["summary"]["total"].AsInt32,
                    Passed = doc["summary"]["passed"].AsInt32,
                    Failed = doc["summary"]["failed"].AsInt32,
                    Remained = doc["summary"]["remained"].AsInt32
                },
                Cycles = doc["cycles"].AsBsonArray.Select(c => new CycleReportItem
                {
                    CycleIndex = c["cycleIndex"].AsInt32,
                    AttemptNumber = c["attemptNumber"].AsInt32,
                    Status = c["status"].AsString
                }).ToList()
            };
        }
    }
}


