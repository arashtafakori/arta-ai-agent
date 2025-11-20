using Domain;
using System.Collections.Generic;
using System.Linq;
using Application;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory
{
    public class InMemoryAiAgentRepository : InMemoryRepositoryBase, IAiAgentRepository
    {
        public InMemoryAiAgentRepository(string databaseName) : base(databaseName) { }

        public IEnumerable<AiAgent> GetAll()
        {
            _db.Database.EnsureCreated();
            return _db.AiAgents.AsNoTracking()
                .OrderBy(a => a.Name)
                .Select(a => new AiAgent(a.Id, a.Name, a.ApiKey, a.IsEnabled, a.VersionId, a.UpdatedAt))
                .ToList();
        }

        public AiAgent? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var a = _db.AiAgents.AsNoTracking().FirstOrDefault(x => x.Id == id);
            return a == null ? null : new AiAgent(a.Id, a.Name, a.ApiKey, a.IsEnabled, a.VersionId, a.UpdatedAt);
        }

        public AiAgent? GetByName(string name)
        {
            _db.Database.EnsureCreated();
            var a = _db.AiAgents.AsNoTracking().FirstOrDefault(x => x.Name == name);
            return a == null ? null : new AiAgent(a.Id, a.Name, a.ApiKey, a.IsEnabled, a.VersionId, a.UpdatedAt);
        }

        public void Add(AiAgent aiAgent)
        {
            _db.Database.EnsureCreated();
            _db.AiAgents.Add(new AiAgentEntity
            {
                Id = aiAgent.Id,
                Name = aiAgent.Name,
                ApiKey = aiAgent.ApiKey,
                IsEnabled = aiAgent.IsEnabled,
                VersionId = aiAgent.VersionId,
                UpdatedAt = aiAgent.UpdatedAt
            });
            _db.SaveChanges();
        }

        public void Remove(AiAgent aiAgent)
        {
            _db.Database.EnsureCreated();
            var entity = _db.AiAgents.Local.FirstOrDefault(e => e.Id == aiAgent.Id) ?? new AiAgentEntity { Id = aiAgent.Id };
            if (_db.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }
            _db.AiAgents.Remove(entity);
            _db.SaveChanges();
        }

        public void UpdateInfo(AiAgent aiAgent)
        {
            _db.Database.EnsureCreated();
            var entity = _db.AiAgents.FirstOrDefault(e => e.Id == aiAgent.Id);
            if (entity == null) return;
            entity.Name = aiAgent.Name;
            entity.ApiKey = aiAgent.ApiKey;
            entity.IsEnabled = aiAgent.IsEnabled;
            entity.VersionId = aiAgent.VersionId;
            entity.UpdatedAt = aiAgent.UpdatedAt;
            _db.SaveChanges();
        }

        public void Clear()
        {
            _db.AiAgents.RemoveRange(_db.AiAgents);
            _db.SaveChanges();
        }
    }
}
