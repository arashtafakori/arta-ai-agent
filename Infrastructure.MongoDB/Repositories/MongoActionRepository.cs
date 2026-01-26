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

        public async Task AddAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var doc = new BsonDocument
            {
                { "_id", action.Id },
                { "name", action.Name },
                { "description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value },
                { "actionType", action.ActionType },
                { "globalConfiguration", action.GlobalConfiguration != null ? (BsonValue)action.GlobalConfiguration : BsonNull.Value },
                { "steps", action.Steps != null ? (BsonValue)action.Steps : BsonNull.Value },
                { "layouts", action.Layouts != null ? (BsonValue)action.Layouts : BsonNull.Value }
            };
            await _collection.InsertOneAsync(doc);
        }

        public async Task UpdateAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", action.Id);
            var update = Builders<BsonDocument>.Update
                .Set("name", action.Name)
                .Set("description", action.Description != null ? (BsonValue)action.Description : BsonNull.Value)
                .Set("actionType", action.ActionType)
                .Set("globalConfiguration", action.GlobalConfiguration != null ? (BsonValue)action.GlobalConfiguration : BsonNull.Value)
                .Set("steps", action.Steps != null ? (BsonValue)action.Steps : BsonNull.Value)
                .Set("layouts", action.Layouts != null ? (BsonValue)action.Layouts : BsonNull.Value);
            await _collection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteAsync(string id)
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", id);
            await _collection.DeleteOneAsync(filter);
        }

        private static Artasoft.ActionFramework.Domain.Action MapToDomain(BsonDocument doc)
        {
            var layoutsValue = doc.Contains("layouts") && !doc["layouts"].IsBsonNull
                ? doc["layouts"].AsString
                : doc.Contains("stepsLayouts") && !doc["stepsLayouts"].IsBsonNull
                    ? doc["stepsLayouts"].AsString
                    : null;

            return new Artasoft.ActionFramework.Domain.Action(
                id: doc["_id"].AsString,
                name: doc["name"].AsString,
                description: doc.Contains("description") && !doc["description"].IsBsonNull ? doc["description"].AsString : null,
                actionType: doc["actionType"].AsString,
                globalConfiguration: doc.Contains("globalConfiguration") && !doc["globalConfiguration"].IsBsonNull ? doc["globalConfiguration"].AsString : null,
                steps: doc.Contains("steps") && !doc["steps"].IsBsonNull ? doc["steps"].AsString : null,
                layouts: layoutsValue
            );
        }
    }
}

