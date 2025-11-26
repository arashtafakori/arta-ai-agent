using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class AiAgent
    {
        public string Id { get; }
        public string Type { get; private set; }
        public string Name { get; private set; }
        public string? Configuration { get; private set; }
        public bool IsEnabled { get; private set; }
        public int Order { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public AiAgent(string id, string type, string name, string? configuration, bool isEnabled, int order)
        {
            // Validate Type
            if (string.IsNullOrWhiteSpace(type))
                throw ApplicationValidationException.RequiredField(nameof(Type));
            if (type.Length > 50)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Type), 0, 50);

            // Validate Name
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(Name));
            if (name.Length > 100)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Name), 0, 100);

            // Validate Configuration length (optional)
            if (configuration != null && configuration.Length > 20000)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Configuration), 0, 20000);

            Id = id;
            Type = type.Trim();
            Name = name.Trim();
            Configuration = string.IsNullOrWhiteSpace(configuration) ? null : configuration.Trim();
            IsEnabled = isEnabled;
            Order = order;
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }

        public AiAgent(string id, string type, string name, string? configuration, bool isEnabled, int order, string versionId, DateTime updatedAt)
        {
            Id = id;
            Type = type;
            Name = name;
            Configuration = configuration;
            IsEnabled = isEnabled;
            Order = order;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static AiAgent Create(string type, string name, string? configuration, bool isEnabled, int order)
        {
            var id = NanoId.NewNanoId();
            return new AiAgent(id, type, name, configuration, isEnabled, order);
        }

        public void UpdateInfo(string? type, string? name, string? configuration, bool? isEnabled, int? order)
        {
            if (type != null)
            {
                if (string.IsNullOrWhiteSpace(type))
                    throw ApplicationValidationException.RequiredField(nameof(Type));
                if (type.Length > 50)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Type), 0, 50);
                Type = type.Trim();
            }
            if (name != null)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw ApplicationValidationException.RequiredField(nameof(Name));
                if (name.Length > 100)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Name), 0, 100);
                Name = name.Trim();
            }
            if (configuration != null)
            {
                if (configuration.Length > 20000)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Configuration), 0, 20000);
                Configuration = string.IsNullOrWhiteSpace(configuration) ? null : configuration.Trim();
            }
            if (isEnabled.HasValue)
            {
                IsEnabled = isEnabled.Value;
            }
            if (order.HasValue)
            {
                Order = order.Value;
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
