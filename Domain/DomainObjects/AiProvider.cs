using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class AiProvider
    {
        public string Id { get; }
        public string Profile { get; private set; }
        public string Provider { get; private set; }
        public string Name { get; private set; }
        public string? Configuration { get; private set; }
        public bool IsEnabled { get; private set; }
        public int Order { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public AiProvider(string id, string profile, string provider, string name, string? configuration, bool isEnabled, int order)
        {
            // Validate Provider
            if (string.IsNullOrWhiteSpace(provider))
                throw ApplicationValidationException.RequiredField(nameof(Provider));
            if (provider.Length > 50)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Provider), 0, 50);

            // Validate Name
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(Name));
            if (name.Length > 100)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Name), 0, 100);

            // Validate Configuration length (optional)
            if (configuration != null && configuration.Length > 20000)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Configuration), 0, 20000);

            Id = id;
            Profile = string.IsNullOrWhiteSpace(profile) ? string.Empty : profile.Trim();
            Provider = provider.Trim();
            Name = name.Trim();
            Configuration = string.IsNullOrWhiteSpace(configuration) ? null : configuration.Trim();
            IsEnabled = isEnabled;
            Order = order;
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }

        public AiProvider(string id, string profile, string provider, string name, string? configuration, bool isEnabled, int order, string versionId, DateTime updatedAt)
        {
            Id = id;
            Profile = profile;
            Provider = provider;
            Name = name;
            Configuration = configuration;
            IsEnabled = isEnabled;
            Order = order;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static AiProvider Create(string profile, string provider, string name, string? configuration, bool isEnabled, int order)
        {
            var id = NanoId.NewNanoId();
            return new AiProvider(id, profile, provider, name, configuration, isEnabled, order);
        }

        public void UpdateInfo(string? provider, string? name, string? configuration, bool? isEnabled, int? order)
        {
            if (provider != null)
            {
                if (string.IsNullOrWhiteSpace(provider))
                    throw ApplicationValidationException.RequiredField(nameof(Provider));
                if (provider.Length > 50)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Provider), 0, 50);
                Provider = provider.Trim();
            }
            if (name != null)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw ApplicationValidationException.RequiredField(nameof(Name));
                if (name.Length > 100)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Name), 0, 100);
                Name = name.Trim();
            }
            if (configuration != null)
            {
                if (configuration.Length > 20000)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.AiProvider, nameof(Configuration), 0, 20000);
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
