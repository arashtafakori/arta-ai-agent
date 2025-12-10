using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Artasoft.Utils.Application;
using Domain;

namespace Application
{
    public class ConversationTagService
    {
        private readonly IConversationTagRepository _repository;
        private readonly IChronicleClient _chronicleClient;

        public ConversationTagService(IConversationTagRepository repository, IChronicleClient chronicleClient)
        {
            _repository = repository;
            _chronicleClient = chronicleClient;
        }

        public IEnumerable<ConversationTag> List(string entityName, string tagType)
        {
            return _repository.GetForScope(entityName, tagType);
        }

        public IEnumerable<ConversationTag> Search(string entityName, string tagType, string query, int? limit = null)
        {
            return _repository.Search(entityName, tagType, query, limit);
        }

        public ConversationTag Create(string entityName, string tagType, string tagName)
        {
            if (string.IsNullOrWhiteSpace(entityName))
                throw ApplicationValidationException.RequiredField(nameof(entityName));
            if (string.IsNullOrWhiteSpace(tagType))
                throw ApplicationValidationException.RequiredField(nameof(tagType));
            if (string.IsNullOrWhiteSpace(tagName))
                throw ApplicationValidationException.RequiredField(nameof(tagName));

            var existing = _repository.GetByComposite(entityName.Trim(), tagType.Trim(), tagName.Trim());
            if (existing != null)
                throw new ApplicationValidationException("A tag with the same name already exists in this scope.");

            var tag = ConversationTag.Create(entityName, tagType, tagName);
            _repository.Add(tag);

            var json = SerializeSnapshot(tag);
            var enhanced = AddAction(json, "Conversation tag created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationTag, tag.Id, enhanced);

            return tag;
        }

        public ConversationTag Update(string id, string tagName)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw ApplicationValidationException.RequiredField(nameof(id));
            if (string.IsNullOrWhiteSpace(tagName))
                throw ApplicationValidationException.RequiredField(nameof(tagName));

            var tag = _repository.GetById(id);
            if (tag == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationTag);

            // Ensure uniqueness within the same scope
            var scoped = _repository.GetForScope(tag.EntityName, tag.TagType);
            if (scoped.Any(t => !ReferenceEquals(t, tag) && string.Equals(t.TagName, tagName.Trim(), System.StringComparison.OrdinalIgnoreCase)))
                throw new ApplicationValidationException("A tag with the same name already exists in this scope.");

            tag.Rename(tagName);
            _repository.Update(tag);

            var json = SerializeSnapshot(tag);
            var enhanced = AddAction(json, "Conversation tag updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationTag, tag.Id, enhanced);

            return tag;
        }

        public void Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw ApplicationValidationException.RequiredField(nameof(id));

            var tag = _repository.GetById(id);
            if (tag == null) return;

            _repository.Remove(tag);

            var json = SerializeSnapshot(tag, deleted: true);
            var enhanced = AddAction(json, "Conversation tag deleted");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationTag, tag.Id, enhanced);
        }

        /// <summary>
        /// Ensures that a tag exists for the given scope and name, creating it when necessary.
        /// Returns the tag identifier.
        /// </summary>
        public string EnsureTagId(string entityName, string tagType, string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName))
                throw ApplicationValidationException.RequiredField(nameof(tagName));

            var existing = _repository.GetByComposite(entityName.Trim(), tagType.Trim(), tagName.Trim());
            if (existing != null)
                return existing.Id;

            var created = Create(entityName, tagType, tagName);
            return created.Id;
        }

        private static string SerializeSnapshot(ConversationTag tag, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = tag.Id,
                ["entityName"] = tag.EntityName,
                ["tagType"] = tag.TagType,
                ["tagName"] = tag.TagName,
                ["versionId"] = tag.VersionId,
                ["updatedAt"] = tag.UpdatedAt
            };
            if (deleted) payload["deleted"] = true;
            return JsonSerializer.Serialize(payload);
        }

        private static string AddAction(string snapshotJson, string actionMessage)
        {
            try
            {
                var snapshot = JsonSerializer.Deserialize<Dictionary<string, object?>>(snapshotJson);
                if (snapshot != null)
                {
                    snapshot["action"] = actionMessage;
                    return JsonSerializer.Serialize(snapshot);
                }
            }
            catch
            {
                // fall back to raw snapshot
            }
            return snapshotJson;
        }
    }
}


