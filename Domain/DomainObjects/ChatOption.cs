using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ChatOption
    {
        public string Id { get; }
        public string Profile { get; private set; }
        public string UserId { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public string Name { get; private set; }
        public bool Enabled { get; private set; }
        public string Description { get; private set; }
        public bool Protected { get; private set; }
        public string PayloadJson { get; private set; }

        public ChatOption(
            string id,
            string profile,
            string userId,
            string name,
            bool enabled,
            bool @protected,
            string payloadJson,
            string? description = null)
            : this(
                id,
                profile,
                userId,
                name,
                enabled,
                @protected,
                payloadJson,
                description,
                DateTime.UtcNow)
        {
        }

        public ChatOption(
            string id,
            string profile,
            string userId,
            string name,
            bool enabled,
            bool @protected,
            string payloadJson,
            string? description,
            DateTime updatedAt)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));

            Profile = string.IsNullOrWhiteSpace(profile) ? string.Empty : profile.Trim();
            UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            Name = NormalizeRequired(name, nameof(Name), DomainConstraints.Length250);
            Enabled = enabled;
            Protected = @protected;
            Description = NormalizeOptional(description, nameof(Description), DomainConstraints.Length5000);
            PayloadJson = payloadJson ?? "{}";

            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ChatOption CreateBase(string profile, string userId, string name, bool enabled = true, bool @protected = false, string? payloadJson = null, string? description = null)
        {
            var id = NanoId.NewNanoId();
            return new ChatOption(
                id,
                profile: profile,
                userId: userId,
                name: name,
                enabled: enabled,
                @protected: @protected,
                payloadJson: payloadJson ?? "{}",
                description: description);
        }

        public void UpdateBase(string? userId, string? name, bool? enabled, bool? @protected, string? description)
        {
            if (userId != null)
            {
                UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            }

            if (name != null)
            {
                Name = NormalizeRequired(name, nameof(Name), DomainConstraints.Length250);
            }

            if (enabled != null)
            {
                Enabled = enabled.Value;
            }

            if (@protected != null)
            {
                Protected = @protected.Value;
            }

            if (description != null)
            {
                Description = NormalizeOptional(description, nameof(Description), DomainConstraints.Length5000);
            }

            BumpVersion();
        }

        public void UpdatePayload(string payloadJson)
        {
            PayloadJson = payloadJson ?? "{}";
            BumpVersion();
        }

        private static string NormalizeRequired(string value, string propertyName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw ApplicationValidationException.RequiredField(propertyName);

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatOption, propertyName, 1, maxLength);

            return trimmed;
        }

        private static string NormalizeOptional(string? value, string propertyName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatOption, propertyName, 0, maxLength);

            return trimmed;
        }

        private void BumpVersion()
        {
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public enum ChatOptionChangeType
    {
        Created,
        BaseUpdated,
        PayloadUpdated,
        Deleted,
        Duplicated
    }
}


