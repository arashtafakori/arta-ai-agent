using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class AiAgent
    {
        public string Id { get; }
        public string Name { get; private set; }
        public string? ApiKey { get; private set; }
        public bool IsEnabled { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public AiAgent(string id, string name, string? apiKey, bool isEnabled)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(Name));
            if (name.Length > DomainConstraints.AiAgentEntity.NameMaxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Name), 0, DomainConstraints.AiAgentEntity.NameMaxLength);
            if (apiKey != null && apiKey.Length > DomainConstraints.AiAgentEntity.ApiKeyMaxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(ApiKey), 0, DomainConstraints.AiAgentEntity.ApiKeyMaxLength);

            Id = id;
            Name = name.Trim();
            ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
            IsEnabled = isEnabled;
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }

        public AiAgent(string id, string name, string? apiKey, bool isEnabled, string versionId, DateTime updatedAt)
        {
            Id = id;
            Name = name;
            ApiKey = apiKey;
            IsEnabled = isEnabled;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static AiAgent Create(string name, string? apiKey, bool isEnabled)
        {
            var id = NanoId.NewNanoId();
            return new AiAgent(id, name, apiKey, isEnabled);
        }

        public void UpdateInfo(string? name, string? apiKey, bool? isEnabled)
        {
            if (name != null)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw ApplicationValidationException.RequiredField(nameof(Name));
                if (name.Length > DomainConstraints.AiAgentEntity.NameMaxLength)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Name), 0, DomainConstraints.AiAgentEntity.NameMaxLength);
                Name = name.Trim();
            }
            if (apiKey != null)
            {
                if (apiKey.Length > DomainConstraints.AiAgentEntity.ApiKeyMaxLength)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(ApiKey), 0, DomainConstraints.AiAgentEntity.ApiKeyMaxLength);
                ApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
            }
            if (isEnabled.HasValue)
            {
                IsEnabled = isEnabled.Value;
            }
            BumpVersion();
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
