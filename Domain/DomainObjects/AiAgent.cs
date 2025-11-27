using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class AiAgent
    {
        public string Id { get; }
        public string Service { get; private set; }
        public string Name { get; private set; }
        public string? Configuration { get; private set; }
        public bool IsEnabled { get; private set; }
        public int Order { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public AiAgent(string id, string service, string name, string? configuration, bool isEnabled, int order)
        {
            // Validate Service
            if (string.IsNullOrWhiteSpace(service))
                throw ApplicationValidationException.RequiredField(nameof(Service));
            if (service.Length > 50)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Service), 0, 50);

            // Validate Name
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(Name));
            if (name.Length > 100)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Name), 0, 100);

            // Validate Configuration length (optional)
            if (configuration != null && configuration.Length > 20000)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Configuration), 0, 20000);

            Id = id;
            Service = service.Trim();
            Name = name.Trim();
            Configuration = string.IsNullOrWhiteSpace(configuration) ? null : configuration.Trim();
            IsEnabled = isEnabled;
            Order = order;
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }

        public AiAgent(string id, string service, string name, string? configuration, bool isEnabled, int order, string versionId, DateTime updatedAt)
        {
            Id = id;
            Service = service;
            Name = name;
            Configuration = configuration;
            IsEnabled = isEnabled;
            Order = order;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static AiAgent Create(string service, string name, string? configuration, bool isEnabled, int order)
        {
            var id = NanoId.NewNanoId();
            return new AiAgent(id, service, name, configuration, isEnabled, order);
        }

        public void UpdateInfo(string? service, string? name, string? configuration, bool? isEnabled, int? order)
        {
            if (service != null)
            {
                if (string.IsNullOrWhiteSpace(service))
                    throw ApplicationValidationException.RequiredField(nameof(Service));
                if (service.Length > 50)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiAgent, nameof(Service), 0, 50);
                Service = service.Trim();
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
