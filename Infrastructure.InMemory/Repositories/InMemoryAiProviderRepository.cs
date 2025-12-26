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
        private readonly ICurrentUserService _currentUserService;

        public InMemoryAiProviderRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public IEnumerable<AiProvider> GetAll()
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            return _db.AiProviders.AsNoTracking()
                .Where(a => a.Profile == profile)
                .OrderBy(a => a.Name)
                .Select(a => new AiProvider(a.Id, a.Profile, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt))
                .ToList();
        }

        public AiProvider? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var a = _db.AiProviders.AsNoTracking().FirstOrDefault(x => x.Id == id && x.Profile == profile);
            return a == null ? null : new AiProvider(a.Id, a.Profile, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt);
        }

        public AiProvider? GetByName(string name)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var a = _db.AiProviders.AsNoTracking().FirstOrDefault(x => x.Name == name && x.Profile == profile);
            return a == null ? null : new AiProvider(a.Id, a.Profile, a.Provider, a.Name, a.Configuration, a.IsEnabled, a.Order, a.VersionId, a.UpdatedAt);
        }

        public void Add(AiProvider aiProvider)
        {
            _db.Database.EnsureCreated();
            _db.AiProviders.Add(new AiProviderEntity
            {
                Id = aiProvider.Id,
                Profile = aiProvider.Profile,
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
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.AiProviders.Local.FirstOrDefault(e => e.Id == aiProvider.Id && e.Profile == profile) ?? new AiProviderEntity { Id = aiProvider.Id, Profile = profile };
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
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.AiProviders.FirstOrDefault(e => e.Id == aiProvider.Id && e.Profile == profile);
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
            var profile = _currentUserService.Profile ?? string.Empty;
            var entities = _db.AiProviders.Where(a => a.Profile == profile);
            _db.AiProviders.RemoveRange(entities);
            _db.SaveChanges();
        }
    }
}
