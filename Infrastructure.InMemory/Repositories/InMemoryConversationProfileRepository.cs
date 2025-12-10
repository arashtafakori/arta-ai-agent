using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryConversationProfileRepository : InMemoryRepositoryBase, IConversationProfileRepository
    {
        public InMemoryConversationProfileRepository(string databaseName) : base(databaseName)
        {
        }

        public IEnumerable<ConversationProfile> GetAll()
        {
            return _db.ConversationProfiles
                .OrderBy(p => p.Title)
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
                e.Title = profile.Title;
                e.ProfileVersion = profile.ProfileVersion;
                e.IsEnabled = profile.IsEnabled;
                e.UserId = profile.UserId;
                e.PayloadJson = profile.PayloadJson;
                e.VersionId = profile.VersionId;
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
            Title = p.Title,
            ProfileVersion = p.ProfileVersion,
            IsEnabled = p.IsEnabled,
            UserId = p.UserId,
            PayloadJson = p.PayloadJson,
            VersionId = p.VersionId,
            UpdatedAt = p.UpdatedAt,
        };

        private static ConversationProfile FromEntity(ConversationProfileEntity e) =>
            new ConversationProfile(e.Id, e.Title, e.ProfileVersion, e.IsEnabled, e.UserId, e.PayloadJson, e.VersionId, e.UpdatedAt);
    }
}


