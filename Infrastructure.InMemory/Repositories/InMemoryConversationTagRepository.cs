using System;
using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryConversationTagRepository : InMemoryRepositoryBase, IConversationTagRepository
    {
        public InMemoryConversationTagRepository(string databaseName) : base(databaseName)
        {
        }

        public ConversationTag? GetById(string id)
        {
            var e = _db.ConversationTags.FirstOrDefault(x => x.Id == id);
            return e == null ? null : FromEntity(e);
        }

        public ConversationTag? GetByComposite(string entityName, string tagType, string tagName)
        {
            var e = _db.ConversationTags.FirstOrDefault(x =>
                x.EntityName == entityName &&
                x.TagType == tagType &&
                x.TagName.ToLower() == tagName.ToLower());
            return e == null ? null : FromEntity(e);
        }

        public IEnumerable<ConversationTag> GetForScope(string entityName, string tagType)
        {
            return _db.ConversationTags
                .Where(x => x.EntityName == entityName && x.TagType == tagType)
                .Select(FromEntity)
                .ToList();
        }

        public IEnumerable<ConversationTag> Search(string entityName, string tagType, string query, int? limit = null)
        {
            var tags = _db.ConversationTags
                .Where(t => t.EntityName == entityName &&
                            t.TagType == tagType &&
                            t.TagName.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(FromEntity);

            if (limit.HasValue)
            {
                tags = tags.Take(limit.Value);
            }

            return tags.ToList();
        }

        public void Add(ConversationTag tag)
        {
            _db.ConversationTags.Add(ToEntity(tag));
            _db.SaveChanges();
        }

        public void Update(ConversationTag tag)
        {
            var e = _db.ConversationTags.FirstOrDefault(x => x.Id == tag.Id);
            if (e != null)
            {
                e.EntityName = tag.EntityName;
                e.TagType = tag.TagType;
                e.TagName = tag.TagName;
                e.VersionId = tag.VersionId;
                e.UpdatedAt = tag.UpdatedAt;
                _db.SaveChanges();
            }
        }

        public void Remove(ConversationTag tag)
        {
            var e = _db.ConversationTags.FirstOrDefault(x => x.Id == tag.Id);
            if (e != null)
            {
                _db.ConversationTags.Remove(e);
                _db.SaveChanges();
            }
        }

        public void Clear()
        {
            _db.ConversationTags.RemoveRange(_db.ConversationTags);
            _db.SaveChanges();
        }

        private static ConversationTagEntity ToEntity(ConversationTag t) => new ConversationTagEntity
        {
            Id = t.Id,
            EntityName = t.EntityName,
            TagType = t.TagType,
            TagName = t.TagName,
            VersionId = t.VersionId,
            UpdatedAt = t.UpdatedAt,
        };

        private static ConversationTag FromEntity(ConversationTagEntity e) =>
            new ConversationTag(e.Id, e.EntityName, e.TagType, e.TagName, e.VersionId, e.UpdatedAt);
    }
}


