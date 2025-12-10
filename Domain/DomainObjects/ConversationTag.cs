using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    /// <summary>
    /// Generic tag entity for conversation-related configuration.
    /// Tags are uniquely identified by the tuple (EntityName, TagType, TagName).
    /// </summary>
    public class ConversationTag
    {
        public string Id { get; }
        public string EntityName { get; private set; }
        public string TagType { get; private set; }
        public string TagName { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public ConversationTag(string id, string entityName, string tagType, string tagName)
            : this(id, entityName, tagType, tagName, NanoId.NewNanoId(), DateTime.UtcNow)
        {
        }

        public ConversationTag(string id, string entityName, string tagType, string tagName, string versionId, DateTime updatedAt)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));

            EntityName = NormalizeRequired(entityName, nameof(EntityName), DomainConstraints.Length100);
            TagType = NormalizeRequired(tagType, nameof(TagType), DomainConstraints.Length100);
            TagName = NormalizeRequired(tagName, nameof(TagName), DomainConstraints.Length250);

            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ConversationTag Create(string entityName, string tagType, string tagName)
        {
            var id = NanoId.NewNanoId();
            return new ConversationTag(id, entityName, tagType, tagName);
        }

        public void Rename(string newTagName)
        {
            TagName = NormalizeRequired(newTagName, nameof(TagName), DomainConstraints.Length250);
            BumpVersion();
        }

        public void UpdateScope(string? entityName, string? tagType)
        {
            if (entityName != null)
            {
                EntityName = NormalizeRequired(entityName, nameof(EntityName), DomainConstraints.Length100);
            }

            if (tagType != null)
            {
                TagType = NormalizeRequired(tagType, nameof(TagType), DomainConstraints.Length100);
            }

            BumpVersion();
        }

        private static string NormalizeRequired(string value, string propertyName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw Artasoft.Utils.Application.ApplicationValidationException.RequiredField(propertyName);

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ConversationTag, propertyName, 1, maxLength);

            return trimmed;
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}


