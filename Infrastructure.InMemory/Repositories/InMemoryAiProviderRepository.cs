using Domain;
using System.Collections.Generic;
using System.Linq;
using Application;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory
{
    public class InMemoryAiProviderRepository : AiAgentInMemoryRepositoryBase, IAiProviderRepository
    {
        public InMemoryAiProviderRepository(string databaseName) : base(databaseName) { }

        public IEnumerable<AiProvider> GetAll()
        {
            _db.Database.EnsureCreated();
            return _db.AiProviders.AsNoTracking()
                .OrderBy(a => a.Name)
                .Select(a => new AiProvider(a.Id, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt))
                .ToList();
        }

        public AiProvider? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var a = _db.AiProviders.AsNoTracking().FirstOrDefault(x => x.Id == id);
            return a == null ? null : new AiProvider(a.Id, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt);
        }

        public AiProvider? GetByName(string name)
        {
            _db.Database.EnsureCreated();
            var a = _db.AiProviders.AsNoTracking().FirstOrDefault(x => x.Name == name);
            return a == null ? null : new AiProvider(a.Id, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt);
        }

        public void Add(AiProvider aiProvider)
        {
            _db.Database.EnsureCreated();
            _db.AiProviders.Add(new AiProviderEntity
            {
                Id = aiProvider.Id,
                Provider = aiProvider.Provider,
                Name = aiProvider.Name,
                Configuration = aiProvider.Configuration,
                IsEnabled = aiProvider.IsEnabled,
                Order = aiProvider.Order,
                VersionId = aiProvider.VersionId,
                UpdatedAt = aiProvider.UpdatedAt
            });
            _db.SaveChanges();
        }

        public void Remove(AiProvider aiProvider)
        {
            _db.Database.EnsureCreated();
            var entity = _db.AiProviders.Local.FirstOrDefault(e => e.Id == aiProvider.Id) ?? new AiProviderEntity { Id = aiProvider.Id };
            if (_db.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }
            _db.AiProviders.Remove(entity);
            _db.SaveChanges();
        }

        public void UpdateInfo(AiProvider aiProvider)
        {
            _db.Database.EnsureCreated();
            var entity = _db.AiProviders.FirstOrDefault(e => e.Id == aiProvider.Id);
            if (entity == null) return;
            entity.Provider = aiProvider.Provider;
            entity.Name = aiProvider.Name;
            entity.Configuration = aiProvider.Configuration;
            entity.IsEnabled = aiProvider.IsEnabled;
            entity.Order = aiProvider.Order;
            entity.VersionId = aiProvider.VersionId;
            entity.UpdatedAt = aiProvider.UpdatedAt;
            _db.SaveChanges();
        }

        public void Clear()
        {
            _db.AiProviders.RemoveRange(_db.AiProviders);
            _db.SaveChanges();
        }
    }
}
