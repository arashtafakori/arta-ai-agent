using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryConversationProfileRepository : AiAgentInMemoryRepositoryBase, IConversationProfileRepository
    {
        public InMemoryConversationProfileRepository(string databaseName) : base(databaseName)
        {
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            return _db.ConversationProfiles
                .OrderByDescending(p => p.UpdatedAt)
                .Select(FromEntity)
                .ToList();
        }

        public ConversationProfile? GetById(string id)
        {
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == id);
            return e == null ? null : FromEntity(e);
        }

        public void Add(ConversationProfile profile)
        {
            _db.ConversationProfiles.Add(ToEntity(profile));
            _db.SaveChanges();
        }

        public void Update(ConversationProfile profile)
        {
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == profile.Id);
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
            var e = _db.ConversationProfiles.FirstOrDefault(x => x.Id == profile.Id);
            if (e != null)
            {
                _db.ConversationProfiles.Remove(e);
                _db.SaveChanges();
            }
        }

        public void Clear()
        {
            _db.ConversationProfiles.RemoveRange(_db.ConversationProfiles);
            _db.SaveChanges();
        }

        private static ConversationProfileEntity ToEntity(ConversationProfile p) => new ConversationProfileEntity
        {
            Id = p.Id,
            UserId = p.UserId,
            Name = p.Name,
            Enabled = p.Enabled,
            Description = p.Description,
            PayloadJson = p.PayloadJson,
            UpdatedAt = p.UpdatedAt,
        };

        private static ConversationProfile FromEntity(ConversationProfileEntity e) =>
            new ConversationProfile(e.Id, e.UserId, e.Name, e.Enabled, e.PayloadJson, e.Description, e.UpdatedAt);
    }
}
