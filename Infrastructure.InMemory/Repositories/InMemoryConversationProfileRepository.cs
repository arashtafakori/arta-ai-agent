using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryConversationProfileRepository : AiAgentInMemoryRepositoryBase, IConversationProfileRepository
    {
        private readonly ICurrentUserService _currentUserService;

        public InMemoryConversationProfileRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            return _db.ConversationProfiles
                .Where(p => p.Profile == profile)
                .OrderByDescending(p => p.UpdatedAt)
                .Select(FromEntity)
                .ToList();
        }

        public ConversationProfile? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == id && x.Profile == profile);
            return e == null ? null : FromEntity(e);
        }

        public Task<ConversationProfile?> GetByIdAsync(string id)
        {
            return Task.FromResult(GetById(id));
        }

        public void Add(ConversationProfile profile)
        {
            _db.ConversationProfiles.Add(ToEntity(profile));
            _db.SaveChanges();
        }

        public void Update(ConversationProfile profile)
        {
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == profile.Id && x.Profile == currentProfile);
            if (e != null)
            {
                e.UserId = profile.UserId;
                e.Name = profile.Name;
                e.Enabled = profile.Enabled;
                e.Description = profile.Description;
                e.PayloadJson = profile.PayloadJson;
                e.UpdatedAt = profile.UpdatedAt;
                _db.SaveChanges();
            }
        }

        public void Remove(ConversationProfile profile)
        {
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == profile.Id && x.Profile == currentProfile);
            if (e != null)
            {
                _db.ConversationProfiles.Remove(e);
                _db.SaveChanges();
            }
        }

        public void Clear()
        {
            var currentProfile = _currentUserService.Profile ?? string.Empty;
            var entities = _db.ConversationProfiles.Where(p => p.Profile == currentProfile);
            _db.ConversationProfiles.RemoveRange(entities);
            _db.SaveChanges();
        }

        private static ConversationProfileEntity ToEntity(ConversationProfile p) => new ConversationProfileEntity
        {
            Id = p.Id,
            Profile = p.Profile,
            UserId = p.UserId,
            Name = p.Name,
            Enabled = p.Enabled,
            Description = p.Description,
            PayloadJson = p.PayloadJson,
            UpdatedAt = p.UpdatedAt,
        };

        private static ConversationProfile FromEntity(ConversationProfileEntity e) =>
            new ConversationProfile(e.Id, e.Profile, e.UserId, e.Name, e.Enabled, e.PayloadJson, e.Description, e.UpdatedAt);
    }
}
